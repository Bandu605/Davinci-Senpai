// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Core/QuestSaveSystem.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;

/// <summary>
/// Handles serialization, persistence, and management of quest save data.
/// Supports both temporary (session-only) and persistent save modes with automatic
/// save/load functionality. Integrates with QuestManager for complete quest state preservation.
/// </summary>
public class QuestSaveSystem : MonoBehaviour
{
    /// <summary>
    /// Gets the singleton instance of the QuestSaveSystem.
    /// </summary>
    public static QuestSaveSystem Instance { get; private set; }

    [Header("Save Settings")]
    [SerializeField] private string saveFileName = "quest_temp.json"; // Changed to temporary
    [SerializeField] private bool autoSaveEnabled = true;
    [SerializeField] private float autoSaveInterval = 60f; // seconds

    [Header("Temporary Mode")]
    [SerializeField] private bool isTemporaryFile = true; // New field

    /// <summary>
    /// Gets the full path to the save file based on application persistent data path.
    /// </summary>
    private string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);

    private float autoSaveTimer = 0f;
    private bool hasPendingSave = false;

    /// <summary>
    /// Initializes the singleton instance and configures save file management.
    /// Deletes temporary files on startup if in temporary mode.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // If we're in temporary mode, delete the file on startup
            if (isTemporaryFile && File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
                Debug.Log($"🗑️ Temporary quest file deleted on startup: {saveFileName}");
            }

            Debug.Log("💾 QuestSaveSystem initialized as Instance");
            Debug.Log($"📁 Mode: {(isTemporaryFile ? "TEMPORARY" : "PERSISTENT")}");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Loads quest data only if not in temporary mode.
    /// </summary>
    private void Start()
    {
        // Load only if not in temporary mode
        if (!isTemporaryFile)
        {
            LoadQuestData();
        }
        else
        {
            Debug.Log("⏸️ Temporary mode - skipping initial load");
        }
    }

    /// <summary>
    /// Handles automatic saving based on configured interval.
    /// </summary>
    private void Update()
    {
        if (autoSaveEnabled)
        {
            autoSaveTimer += Time.deltaTime;
            if (autoSaveTimer >= autoSaveInterval)
            {
                autoSaveTimer = 0f;
                SaveQuestData();
            }
        }
    }

    /// <summary>
    /// Manages save file cleanup or persistence when the application quits.
    /// </summary>
    private void OnApplicationQuit()
    {
        // If we're in temporary mode, delete the file
        if (isTemporaryFile)
        {
            DeleteTemporarySave();
        }
        else
        {
            SaveQuestData();
        }
    }

    /// <summary>
    /// Handles saving when the application is paused (mobile platforms).
    /// </summary>
    /// <param name="pauseStatus">True if application is paused, false if resumed.</param>
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && !isTemporaryFile)
        {
            SaveQuestData();
        }
    }

    /// <summary>
    /// Saves all current quest data to disk.
    /// </summary>
    public void SaveQuestData()
    {
        if (QuestManager.Instance == null)
        {
            Debug.LogWarning("⚠️ Cannot save: QuestManager not found");
            return;
        }

        if (isTemporaryFile)
        {
            Debug.Log("💾 TEMPORARY quest save (will be deleted on exit)");
        }

        try
        {
            var saveData = new QuestSaveData
            {
                activeQuests = QuestManager.Instance.GetActiveQuests()
                    .Select(q => new QuestData(q))
                    .ToList(),
                completedQuests = QuestManager.Instance.GetCompletedQuests()
                    .Select(q => new QuestData(q))
                    .ToList(),
                saveTimestamp = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };

            string json = JsonUtility.ToJson(saveData, true);
            File.WriteAllText(SaveFilePath, json);

            Debug.Log($"💾 Quest data saved: {saveData.activeQuests.Count} active, {saveData.completedQuests.Count} completed");
            Debug.Log($"📁 File: {SaveFilePath}");
            hasPendingSave = false;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to save quest data: {e.Message}");
        }
    }

    /// <summary>
    /// Loads quest data from disk and restores quest states.
    /// </summary>
    public void LoadQuestData()
    {
        if (!File.Exists(SaveFilePath))
        {
            Debug.Log("📂 No save file found - starting fresh");
            return;
        }

        if (QuestManager.Instance == null)
        {
            Debug.LogWarning("⚠️ Cannot load: QuestManager not found");
            return;
        }

        try
        {
            string json = File.ReadAllText(SaveFilePath);
            QuestSaveData saveData = JsonUtility.FromJson<QuestSaveData>(json);

            if (saveData == null)
            {
                Debug.LogWarning("⚠️ Save data is corrupted or empty");
                return;
            }

            // First clear current state
            ClearCurrentQuestState();

            foreach (var questData in saveData.activeQuests)
            {
                RestoreQuest(questData, QuestStatus.Active);
            }

            foreach (var questData in saveData.completedQuests)
            {
                RestoreQuest(questData, QuestStatus.Completed);
            }

            Debug.Log($"📂 Quest data loaded: {saveData.activeQuests.Count} active, {saveData.completedQuests.Count} completed");
            Debug.Log($"   Last saved: {saveData.saveTimestamp}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Failed to load quest data: {e.Message}");
        }
    }

    /// <summary>
    /// Clears the current quest state in QuestManager using reflection.
    /// </summary>
    private void ClearCurrentQuestState()
    {
        // Use reflection to access QuestManager's private lists
        var activeQuestsField = typeof(QuestManager).GetField("activeQuests",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var completedQuestsField = typeof(QuestManager).GetField("completedQuests",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (activeQuestsField != null)
        {
            activeQuestsField.SetValue(QuestManager.Instance, new List<Quest>());
        }

        if (completedQuestsField != null)
        {
            completedQuestsField.SetValue(QuestManager.Instance, new List<Quest>());
        }

        Debug.Log("🧹 Current quest state cleared");
    }

    /// <summary>
    /// Restores a single quest from saved data to the specified status.
    /// </summary>
    /// <param name="questData">The saved quest data to restore.</param>
    /// <param name="targetStatus">The target status for the restored quest.</param>
    private void RestoreQuest(QuestData questData, QuestStatus targetStatus)
    {
        Quest quest = new Quest
        {
            questID = questData.questID,
            questName = questData.questName,
            questDescription = questData.questDescription,
            questType = questData.questType,
            status = targetStatus,
            startTime = questData.startTime,
            completionTime = questData.completionTime,
            objectives = questData.objectives.Select(od => new QuestObjective
            {
                objectiveID = od.objectiveID,
                description = od.description,
                type = od.type,
                currentProgress = od.currentProgress,
                targetProgress = od.targetProgress,
                isActive = od.isActive,
                isOptional = od.isOptional,
                wasNotified = od.wasNotified
            }).ToList()
        };

        QuestManager.Instance.RegisterQuest(quest);

        if (targetStatus == QuestStatus.Active)
        {
            // Add directly to active list without triggering events
            var activeQuestsField = typeof(QuestManager).GetField("activeQuests",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (activeQuestsField != null)
            {
                var activeQuests = (List<Quest>)activeQuestsField.GetValue(QuestManager.Instance);
                if (!activeQuests.Any(q => q.questID == quest.questID))
                {
                    activeQuests.Add(quest);
                }
            }
        }
        else if (targetStatus == QuestStatus.Completed)
        {
            // Add directly to completed list
            var completedQuestsField = typeof(QuestManager).GetField("completedQuests",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (completedQuestsField != null)
            {
                var completedQuests = (List<Quest>)completedQuestsField.GetValue(QuestManager.Instance);
                if (!completedQuests.Any(q => q.questID == quest.questID))
                {
                    completedQuests.Add(quest);
                }
            }
        }
    }

    /// <summary>
    /// Deletes all save data from disk.
    /// </summary>
    public void DeleteSaveData()
    {
        if (File.Exists(SaveFilePath))
        {
            File.Delete(SaveFilePath);
            Debug.Log("🗑️ Quest save data deleted");
        }
    }

    /// <summary>
    /// Deletes specifically the temporary save file.
    /// </summary>
    public void DeleteTemporarySave()
    {
        if (File.Exists(SaveFilePath))
        {
            File.Delete(SaveFilePath);
            Debug.Log("🗑️ Temporary quest file deleted");
        }
    }

    /// <summary>
    /// Checks if save data exists on disk.
    /// </summary>
    /// <returns>True if save file exists, false otherwise.</returns>
    public bool HasSaveData()
    {
        return File.Exists(SaveFilePath);
    }

    /// <summary>
    /// Forces immediate save (ContextMenu method for testing).
    /// </summary>
    [ContextMenu("Force Save Now")]
    public void ForceSave()
    {
        SaveQuestData();
    }

    /// <summary>
    /// Forces immediate load (ContextMenu method for testing).
    /// </summary>
    [ContextMenu("Force Load Now")]
    public void ForceLoad()
    {
        LoadQuestData();
    }

    /// <summary>
    /// Deletes save file (ContextMenu method for testing).
    /// </summary>
    [ContextMenu("Delete Save File")]
    public void DeleteSave()
    {
        DeleteSaveData();
    }

    /// <summary>
    /// Switches to temporary mode where saves are deleted on exit (ContextMenu method).
    /// </summary>
    [ContextMenu("Switch to Temporary Mode")]
    public void SwitchToTemporaryMode()
    {
        isTemporaryFile = true;
        DeleteTemporarySave();
        Debug.Log("🔄 Temporary mode activated - saves will be deleted on exit");
    }

    /// <summary>
    /// Switches to persistent mode where saves are retained (ContextMenu method).
    /// </summary>
    [ContextMenu("Switch to Persistent Mode")]
    public void SwitchToPersistentMode()
    {
        isTemporaryFile = false;
        Debug.Log("🔄 Persistent mode activated - saves will be retained");
    }

    /// <summary>
    /// Displays debug information about the save file (ContextMenu method).
    /// </summary>
    [ContextMenu("Debug Save File Info")]
    public void DebugSaveFileInfo()
    {
        if (File.Exists(SaveFilePath))
        {
            FileInfo info = new FileInfo(SaveFilePath);
            Debug.Log($"📁 File: {info.Name}");
            Debug.Log($"📏 Size: {info.Length} bytes");
            Debug.Log($"📅 Created: {info.CreationTime}");
            Debug.Log($"✏️ Modified: {info.LastWriteTime}");

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                QuestSaveData data = JsonUtility.FromJson<QuestSaveData>(json);
                if (data != null)
                {
                    Debug.Log($"🎯 Quests: {data.activeQuests.Count} active, {data.completedQuests.Count} completed");
                    Debug.Log($"⏰ Last save: {data.saveTimestamp}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"❌ Error reading file: {e.Message}");
            }
        }
        else
        {
            Debug.Log("📁 No save file found");
        }
    }
}

/// <summary>
/// Serializable container for all quest save data.
/// </summary>
[System.Serializable]
public class QuestSaveData
{
    public List<QuestData> activeQuests = new List<QuestData>();
    public List<QuestData> completedQuests = new List<QuestData>();
    public string saveTimestamp;
}

/// <summary>
/// Serializable representation of a single quest.
/// </summary>
[System.Serializable]
public class QuestData
{
    public string questID;
    public string questName;
    public string questDescription;
    public QuestType questType;
    public float startTime;
    public float completionTime;
    public List<ObjectiveData> objectives = new List<ObjectiveData>();

    public QuestData() { }

    public QuestData(Quest quest)
    {
        questID = quest.questID;
        questName = quest.questName;
        questDescription = quest.questDescription;
        questType = quest.questType;
        startTime = quest.startTime;
        completionTime = quest.completionTime;
        objectives = quest.objectives.Select(o => new ObjectiveData(o)).ToList();
    }
}

/// <summary>
/// Serializable representation of a single quest objective.
/// </summary>
[System.Serializable]
public class ObjectiveData
{
    public string objectiveID;
    public string description;
    public ObjectiveType type;
    public int currentProgress;
    public int targetProgress;
    public bool isActive;
    public bool isOptional;
    public bool wasNotified;

    public ObjectiveData() { }

    public ObjectiveData(QuestObjective objective)
    {
        objectiveID = objective.objectiveID;
        description = objective.description;
        type = objective.type;
        currentProgress = objective.currentProgress;
        targetProgress = objective.targetProgress;
        isActive = objective.isActive;
        isOptional = objective.isOptional;
        wasNotified = objective.wasNotified;
    }
}