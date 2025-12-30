// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Core/QuestManager.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Central manager for all quest-related operations including tracking, progression, rewards, and persistence.
/// Implements singleton pattern with comprehensive save/load functionality and event-driven quest updates.
/// Integrates with inventory, character unlocking, and UI systems for complete quest lifecycle management.
/// </summary>
public class QuestManager : MonoBehaviour
{
    /// <summary>
    /// Gets the singleton instance of the QuestManager.
    /// </summary>
    public static QuestManager Instance { get; private set; }

    [Header("Quest Configuration")]
    [SerializeField] private bool debugMode = true;

    /// <summary>
    /// Event triggered when a new quest is started.
    /// </summary>
    public System.Action<Quest> OnQuestStarted;

    /// <summary>
    /// Event triggered when a quest is completed.
    /// </summary>
    public System.Action<Quest> OnQuestCompleted;

    /// <summary>
    /// Event triggered when a quest fails.
    /// </summary>
    public System.Action<Quest> OnQuestFailed;

    /// <summary>
    /// Event triggered when a specific objective is completed.
    /// </summary>
    public System.Action<Quest, QuestObjective> OnObjectiveCompleted;

    /// <summary>
    /// Event triggered when objective progress is updated.
    /// </summary>
    public System.Action<Quest, QuestObjective> OnObjectiveUpdated;

    private List<Quest> activeQuests = new List<Quest>();
    private List<Quest> completedQuests = new List<Quest>();
    private Dictionary<string, Quest> questDatabase = new Dictionary<string, Quest>();

    /// <summary>
    /// Gets or sets whether the quest UI interface is currently open.
    /// </summary>
    public bool IsQuestUIOpen { get; private set; }

    /// <summary>
    /// Initializes the singleton instance and quest database.
    /// Implements persistent singleton pattern across scene loads.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeQuestDatabase();
            Debug.Log("✅ QuestManager initialized");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Sets up input system integration after all objects are initialized.
    /// </summary>
    private void Start()
    {
        if (InputSystem.Instance != null)
        {
            Debug.Log("⌨️ QuestManager ready for input binding");
        }
    }

    /// <summary>
    /// Update loop - note: HUD toggling is now handled by SimpleQuestHUD.
    /// </summary>
    private void Update()
    {
        // Note: HUD toggling is now handled by SimpleQuestHUD
    }

    /// <summary>
    /// Initializes the internal quest database structure.
    /// </summary>
    private void InitializeQuestDatabase()
    {
        Debug.Log("📚 Quest database initialized");
    }

    /// <summary>
    /// Registers a quest in the manager's database for future reference.
    /// </summary>
    /// <param name="quest">The Quest object to register.</param>
    public void RegisterQuest(Quest quest)
    {
        if (quest == null || string.IsNullOrEmpty(quest.questID))
        {
            Debug.LogError("❌ Cannot register null or invalid quest");
            return;
        }

        if (questDatabase.ContainsKey(quest.questID))
        {
            Debug.LogWarning($"⚠️ Quest {quest.questID} already registered - overwriting");
        }

        questDatabase[quest.questID] = quest;
        Debug.Log($"📝 Registered quest: {quest.questName} ({quest.questID})");
    }

    /// <summary>
    /// Starts a quest by its identifier, checking prerequisites and updating quest state.
    /// </summary>
    /// <param name="questID">The unique identifier of the quest to start.</param>
    /// <returns>True if the quest was successfully started, false otherwise.</returns>
    public bool StartQuest(string questID)
    {
        if (!questDatabase.ContainsKey(questID))
        {
            Debug.LogError($"❌ Quest {questID} not found in database");
            return false;
        }

        Quest quest = questDatabase[questID];

        if (IsQuestActive(questID))
        {
            Debug.LogWarning($"⚠️ Quest {questID} is already active");
            return false;
        }

        if (IsQuestCompleted(questID))
        {
            Debug.LogWarning($"⚠️ Quest {questID} already completed");
            return false;
        }

        if (!CheckPrerequisites(quest))
        {
            Debug.LogWarning($"⚠️ Prerequisites not met for quest {questID}");
            return false;
        }

        quest.StartQuest();
        activeQuests.Add(quest);
        OnQuestStarted?.Invoke(quest);

        if (debugMode)
        {
            Debug.Log($"🎯 Quest started: {quest.questName}");
            Debug.Log($"   Objectives: {quest.objectives.Count}");
        }

        return true;
    }

    /// <summary>
    /// Checks if all prerequisite quests are completed for a given quest.
    /// </summary>
    /// <param name="quest">The Quest to check prerequisites for.</param>
    /// <returns>True if all prerequisites are met, false otherwise.</returns>
    private bool CheckPrerequisites(Quest quest)
    {
        if (quest.prerequisiteQuestIDs == null || quest.prerequisiteQuestIDs.Count == 0)
            return true;

        foreach (string prereqID in quest.prerequisiteQuestIDs)
        {
            if (!IsQuestCompleted(prereqID))
            {
                Debug.Log($"⚠️ Prerequisite quest not completed: {prereqID}");
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Updates progress for a specific objective within a quest.
    /// </summary>
    /// <param name="questID">The unique identifier of the quest.</param>
    /// <param name="objectiveID">The unique identifier of the objective.</param>
    /// <param name="progress">The amount of progress to add (default: 1).</param>
    public void UpdateObjective(string questID, string objectiveID, int progress = 1)
    {
        Quest quest = GetActiveQuest(questID);
        if (quest == null)
        {
            Debug.LogWarning($"⚠️ Quest {questID} not active - cannot update objective");
            return;
        }

        QuestObjective objective = quest.GetObjective(objectiveID);
        if (objective == null)
        {
            Debug.LogWarning($"⚠️ Objective {objectiveID} not found in quest {questID}");
            return;
        }

        objective.currentProgress += progress;
        objective.currentProgress = Mathf.Min(objective.currentProgress, objective.targetProgress);

        if (debugMode)
        {
            Debug.Log($"📊 Updated objective: {objective.description} ({objective.currentProgress}/{objective.targetProgress})");
        }

        OnObjectiveUpdated?.Invoke(quest, objective);

        if (objective.IsCompleted && !objective.wasNotified)
        {
            objective.wasNotified = true;
            OnObjectiveCompleted?.Invoke(quest, objective);
            Debug.Log($"✅ Objective completed: {objective.description}");
        }

        if (quest.AreAllObjectivesCompleted())
        {
            CompleteQuest(questID);
        }
    }

    /// <summary>
    /// Completes a quest and distributes rewards.
    /// </summary>
    /// <param name="questID">The unique identifier of the quest to complete.</param>
    public void CompleteQuest(string questID)
    {
        Quest quest = GetActiveQuest(questID);
        if (quest == null)
        {
            Debug.LogWarning($"⚠️ Quest {questID} not active - cannot complete");
            return;
        }

        quest.CompleteQuest();
        activeQuests.Remove(quest);
        completedQuests.Add(quest);

        GiveQuestRewards(quest);
        OnQuestCompleted?.Invoke(quest);

        if (debugMode)
        {
            Debug.Log($"🎉 Quest completed: {quest.questName}");
        }

        if (!string.IsNullOrEmpty(quest.nextQuestID))
        {
            StartQuest(quest.nextQuestID);
        }
    }

    /// <summary>
    /// Distributes rewards for a completed quest including gold, items, and character unlocks.
    /// </summary>
    /// <param name="quest">The completed Quest to reward.</param>
    private void GiveQuestRewards(Quest quest)
    {
        if (quest.rewards == null) return;

        if (quest.rewards.goldReward > 0)
        {
            Debug.Log($"💰 Awarded {quest.rewards.goldReward} gold");
        }

        if (quest.rewards.itemRewards != null)
        {
            foreach (var itemReward in quest.rewards.itemRewards)
            {
                if (PlayerInventory.Instance != null)
                {
                    var item = new InventoryItem(
                        itemReward.itemName,
                        itemReward.itemID,
                        null,
                        $"Quest reward from: {quest.questName}"
                    );
                    PlayerInventory.Instance.AddItem(item);
                    Debug.Log($"🎁 Awarded item: {itemReward.itemName} x{itemReward.quantity}");
                }
            }
        }

        if (quest.rewards.characterUnlock != CharacterSlot.None)
        {
            if (CharacterUnlockSystem.Instance != null)
            {
                CharacterUnlockSystem.Instance.UnlockCharacterThroughStory(quest.rewards.characterUnlock);
                Debug.Log($"🎊 Character unlocked: {quest.rewards.characterUnlock}");
            }
        }
    }

    /// <summary>
    /// Gets an active quest by its identifier.
    /// </summary>
    /// <param name="questID">The unique identifier of the quest.</param>
    /// <returns>The active Quest, or null if not found.</returns>
    public Quest GetActiveQuest(string questID)
    {
        return activeQuests.FirstOrDefault(q => q.questID == questID);
    }

    /// <summary>
    /// Checks if a quest is currently active.
    /// </summary>
    /// <param name="questID">The unique identifier of the quest.</param>
    /// <returns>True if the quest is active, false otherwise.</returns>
    public bool IsQuestActive(string questID)
    {
        return activeQuests.Any(q => q.questID == questID);
    }

    /// <summary>
    /// Checks if a quest has been completed.
    /// </summary>
    /// <param name="questID">The unique identifier of the quest.</param>
    /// <returns>True if the quest is completed, false otherwise.</returns>
    public bool IsQuestCompleted(string questID)
    {
        return completedQuests.Any(q => q.questID == questID);
    }

    /// <summary>
    /// Gets a list of all currently active quests.
    /// </summary>
    /// <returns>A new list containing all active quests.</returns>
    public List<Quest> GetActiveQuests()
    {
        return new List<Quest>(activeQuests);
    }

    /// <summary>
    /// Gets a list of all completed quests.
    /// </summary>
    /// <returns>A new list containing all completed quests.</returns>
    public List<Quest> GetCompletedQuests()
    {
        return new List<Quest>(completedQuests);
    }

    /// <summary>
    /// Displays debug information about all active quests (ContextMenu method).
    /// </summary>
    [ContextMenu("Debug Active Quests")]
    public void DebugActiveQuests()
    {
        Debug.Log("=== 🎯 ACTIVE QUESTS ===");
        Debug.Log($"Total: {activeQuests.Count}");
        foreach (var quest in activeQuests)
        {
            Debug.Log($"\n📌 {quest.questName} ({quest.questID})");
            Debug.Log($"   Status: {quest.status}");
            Debug.Log($"   Objectives: {quest.objectives.Count}");
            foreach (var objective in quest.objectives)
            {
                string status = objective.IsCompleted ? "✅" : "⏳";
                Debug.Log($"   {status} {objective.description} ({objective.currentProgress}/{objective.targetProgress})");
            }
        }
    }

    /// <summary>
    /// Forces completion of the first active quest (ContextMenu method for testing).
    /// </summary>
    [ContextMenu("Force Complete Current Quest")]
    public void ForceCompleteCurrentQuest()
    {
        if (activeQuests.Count > 0)
        {
            CompleteQuest(activeQuests[0].questID);
        }
    }

    // =====================================================================================
    // ✅ SAVE/LOAD QUEST (uses existing classes from SaveData.cs)
    // =====================================================================================

    /// <summary>
    /// Creates serializable save data for all quests (active and completed).
    /// </summary>
    /// <returns>List of QuestSaveEntry containing all quest save data.</returns>
    public List<QuestSaveEntry> GetAllQuestSaveData()
    {
        List<QuestSaveEntry> outData = new List<QuestSaveEntry>();

        void AddQuest(Quest q)
        {
            if (q == null) return;

            QuestSaveEntry e = new QuestSaveEntry
            {
                questID = q.questID,
                status = (int)q.status,
                objectives = new List<ObjectiveSaveEntry>()
            };

            if (q.objectives != null)
            {
                foreach (var o in q.objectives)
                {
                    if (o == null) continue;
                    e.objectives.Add(new ObjectiveSaveEntry
                    {
                        objectiveID = o.objectiveID,
                        currentProgress = o.currentProgress,
                        isActive = o.isActive
                    });
                }
            }

            outData.Add(e);
        }

        foreach (var q in activeQuests) AddQuest(q);
        foreach (var q in completedQuests) AddQuest(q);

        return outData;
    }

    /// <summary>
    /// Loads quest save data and restores quest states.
    /// </summary>
    /// <param name="data">List of QuestSaveEntry containing saved quest data.</param>
    public void LoadAllQuestSaveData(List<QuestSaveEntry> data)
    {
        if (data == null)
        {
            Debug.LogWarning("⚠️ LoadAllQuestSaveData: data null");
            return;
        }

        activeQuests.Clear();
        completedQuests.Clear();

        foreach (var entry in data)
        {
            if (entry == null || string.IsNullOrEmpty(entry.questID)) continue;

            Quest quest = null;

            // if it exists in the database, use that one (preserves name/description/rewards)
            if (questDatabase.TryGetValue(entry.questID, out var dbQuest) && dbQuest != null)
            {
                quest = dbQuest;
            }
            else
            {
                // minimal fallback (doesn't lose the save)
                quest = new Quest
                {
                    questID = entry.questID,
                    questName = entry.questID,
                    questDescription = "",
                    questType = QuestType.Main,
                    objectives = new List<QuestObjective>()
                };

                questDatabase[quest.questID] = quest;
            }

            quest.status = (QuestStatus)entry.status;

            if (quest.objectives == null)
                quest.objectives = new List<QuestObjective>();

            if (entry.objectives != null)
            {
                foreach (var os in entry.objectives)
                {
                    if (os == null || string.IsNullOrEmpty(os.objectiveID)) continue;

                    var obj = quest.GetObjective(os.objectiveID);
                    if (obj == null)
                    {
                        obj = new QuestObjective
                        {
                            objectiveID = os.objectiveID,
                            description = os.objectiveID,
                            type = ObjectiveType.Simple,
                            targetProgress = 1,
                            currentProgress = 0,
                            isActive = false,
                            wasNotified = false
                        };
                        quest.objectives.Add(obj);
                    }

                    obj.currentProgress = os.currentProgress;
                    obj.isActive = os.isActive;

                    // Notify if completed (consistency)
                    if (obj.IsCompleted) obj.wasNotified = true;
                }
            }

            if (quest.status == QuestStatus.Completed)
            {
                if (!completedQuests.Any(q => q.questID == quest.questID))
                    completedQuests.Add(quest);
            }
            else if (quest.status == QuestStatus.Active)
            {
                if (!activeQuests.Any(q => q.questID == quest.questID))
                    activeQuests.Add(quest);
            }
        }

        Debug.Log($"✅ LoadAllQuestSaveData: Active={activeQuests.Count}, Completed={completedQuests.Count}");
    }

    /// <summary>
    /// Forces reactivation of all quest-related behaviors after loading.
    /// </summary>
    public void ForceReactivateAllQuestBehaviours()
    {
        var allBehaviours = FindObjectsOfType<MonoBehaviour>(true);
        int called = 0;

        foreach (var b in allBehaviours)
        {
            if (b == null) continue;

            var m = b.GetType().GetMethod(
                "ReactivateAfterLoad",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);

            if (m == null) continue;

            var ps = m.GetParameters();
            try
            {
                if (ps.Length == 1 && ps[0].ParameterType == typeof(bool))
                {
                    m.Invoke(b, new object[] { true });
                    called++;
                }
                else if (ps.Length == 0)
                {
                    m.Invoke(b, null);
                    called++;
                }
            }
            catch
            {
                // ignore
            }
        }

        Debug.Log($"🔄 ForceReactivateAllQuestBehaviours: called {called} behaviours");
    }
}