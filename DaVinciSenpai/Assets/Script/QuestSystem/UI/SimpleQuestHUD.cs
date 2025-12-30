using UnityEngine;
using System.Collections;
using System.Linq;
using System.Collections.Generic;

public class SimpleQuestHUD : MonoBehaviour
{
    [Header("HUD Configuration")]
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private bool startVisible = true;

    [Header("Display Settings")]
    [SerializeField] private bool showProgressBar = true;
    [SerializeField] private bool showObjectiveCount = true;
    [SerializeField] private bool showOnlyActivePhaseObjectives = true;

    [Header("Style Settings")]
    [SerializeField] private int baseHudWidth = 400;
    [SerializeField] private int baseHudHeight = 120;
    [SerializeField] private int margin = 20;
    [SerializeField] private int objectiveHeight = 22;

    // Palette colori
    private Color brown900 = new Color(0.125f, 0.039f, 0f, 1f);
    private Color brown800 = new Color(0.251f, 0.078f, 0f, 0.85f);
    private Color brown700 = new Color(0.376f, 0.118f, 0f, 1f);
    private Color brown600 = new Color(0.502f, 0.157f, 0f, 1f);
    private Color brown500 = new Color(0.627f, 0.196f, 0f, 1f);

    private Color yellow300 = new Color(1f, 0.91f, 0.77f, 1f);
    private Color yellow400 = new Color(1f, 0.827f, 0.533f, 1f);
    private Color orange500 = new Color(1f, 0.549f, 0f, 1f);
    private Color orange600 = new Color(0.902f, 0.478f, 0f, 1f);
    private Color orange700 = new Color(0.8f, 0.408f, 0f, 1f);

    private Color accentSuccess = new Color(0.565f, 0.933f, 0.565f, 1f);
    private Color accentWarning = new Color(1f, 0.843f, 0f, 1f);
    private Color accentError = new Color(1f, 0.42f, 0.42f, 1f);

    private Quest currentQuest;
    private List<QuestObjective> currentObjectives = new List<QuestObjective>();
    private bool isVisible = true;
    private float currentAlpha = 0.9f;
    private Coroutine fadeCoroutine;

    private GUIStyle titleStyle;
    private GUIStyle objectiveStyle;
    private GUIStyle completedObjectiveStyle;
    private GUIStyle progressTextStyle;
    private GUIStyle instructionsStyle;

    private Texture2D backgroundTex;
    private Texture2D progressBgTex;
    private Texture2D progressFillTex;

    private bool inventoryIsOpen = false;
    private bool questUIIsOpen = false;

    private int currentPhaseIndex = 0;
    private string lastPhaseHash = "";
    private Vector2 scrollPosition;

    private Dictionary<string, List<string>> questPhases = new Dictionary<string, List<string>>()
{
    {
        "tutorial_quest", new List<string>
        {
            "move_wasd,jump_space,crouch_c,toggle_view,run_shift",
            "pickup_key,open_locked_chest,open_unlocked_chest,open_inventory,equip_item,unequip_item",
            "talk_vitruvian"
        }
    },
    {
        "harmonic_towers", new List<string>
        {
            "talk_to_lady,fix_towers",
            "find_musician,defeat_musician",
            "talk_after_combat"
        }
    },
    {
        "mona_lisa_fragments", new List<string>  // AGGIUNGI QUESTA!
        {
            "talk_mona_lisa",
            "collect_fragments",
            "return_to_mona_lisa"
        }
    },
    {
        "labyrinth_escape", new List<string>  // AGGIUNGI QUESTA!
        {
            "talk_to_rac",
            "defeat_rac"
        }
    }
};

    private void Start()
    {
        InitializeStyles();
        StartCoroutine(InitializeWithDelay());
    }

    private void InitializeStyles()
    {
        backgroundTex = CreateColorTexture(brown800);
        progressBgTex = CreateColorTexture(brown700);
        progressFillTex = CreateColorTexture(orange500);

        titleStyle = new GUIStyle();
        titleStyle.normal.textColor = yellow400;
        titleStyle.fontSize = 14;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.UpperLeft;

        objectiveStyle = new GUIStyle();
        objectiveStyle.normal.textColor = yellow300;
        objectiveStyle.fontSize = 12;
        objectiveStyle.wordWrap = true;
        objectiveStyle.alignment = TextAnchor.UpperLeft;

        completedObjectiveStyle = new GUIStyle();
        completedObjectiveStyle.normal.textColor = accentSuccess;
        completedObjectiveStyle.fontSize = 12;
        completedObjectiveStyle.wordWrap = true;
        completedObjectiveStyle.alignment = TextAnchor.UpperLeft;

        progressTextStyle = new GUIStyle();
        progressTextStyle.normal.textColor = orange600;
        progressTextStyle.fontSize = 10;
        progressTextStyle.alignment = TextAnchor.MiddleLeft;

        instructionsStyle = new GUIStyle();
        instructionsStyle.normal.textColor = orange700;
        instructionsStyle.fontSize = 9;
        instructionsStyle.fontStyle = FontStyle.Italic;
        instructionsStyle.alignment = TextAnchor.UpperLeft;
    }

    private Texture2D CreateColorTexture(Color color)
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    private IEnumerator InitializeWithDelay()
    {
        yield return new WaitForSeconds(0.5f);
        questUIIsOpen = startVisible;
        SetHUDVisible(startVisible && !inventoryIsOpen);
        CheckForActiveQuestsImmediately();

        StartCoroutine(MonitorPhaseChanges());
    }

    private IEnumerator MonitorPhaseChanges()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.5f);

            if (currentQuest != null && showOnlyActivePhaseObjectives)
            {
                CheckForPhaseChange();
            }
        }
    }

    private void CheckForPhaseChange()
    {
        string currentPhaseHash = GetCurrentPhaseHash();

        if (currentPhaseHash != lastPhaseHash)
        {
            Debug.Log($"🔄 Phase changed! Old: {lastPhaseHash} -> New: {currentPhaseHash}");
            lastPhaseHash = currentPhaseHash;
            UpdateFilteredObjectives();

            StartCoroutine(PhaseChangeEffect());
        }
    }

    private string GetCurrentPhaseHash()
    {
        if (currentQuest == null || !questPhases.ContainsKey(currentQuest.questID))
            return "none";

        var currentPhase = GetCurrentPhaseObjectives();
        return string.Join("|", currentPhase) + $"|phase:{currentPhaseIndex}";
    }

    private IEnumerator PhaseChangeEffect()
    {
        float originalAlpha = currentAlpha;

        float fadeOutTime = 0.2f;
        float elapsed = 0f;
        while (elapsed < fadeOutTime)
        {
            elapsed += Time.deltaTime;
            currentAlpha = Mathf.Lerp(originalAlpha, 0.1f, elapsed / fadeOutTime);
            yield return null;
        }

        yield return new WaitForSeconds(0.1f);

        elapsed = 0f;
        while (elapsed < fadeOutTime)
        {
            elapsed += Time.deltaTime;
            currentAlpha = Mathf.Lerp(0.1f, originalAlpha, elapsed / fadeOutTime);
            yield return null;
        }

        currentAlpha = originalAlpha;
    }

    private void CheckForActiveQuestsImmediately()
    {
        if (QuestManager.Instance == null) return;

        var activeQuests = QuestManager.Instance.GetActiveQuests();
        if (activeQuests.Count > 0)
        {
            currentQuest = activeQuests[0];
            UpdateFilteredObjectives();
            Debug.Log($"📋 HUD: Found {currentObjectives.Count} objectives for {currentQuest.questName}");
        }
    }

    private void OnEnable()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestStarted += OnQuestStarted;
            QuestManager.Instance.OnQuestCompleted += OnQuestCompleted;
            QuestManager.Instance.OnObjectiveUpdated += OnObjectiveUpdated;
            QuestManager.Instance.OnObjectiveCompleted += OnObjectiveCompleted;
        }
    }

    private void OnDisable()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnQuestStarted -= OnQuestStarted;
            QuestManager.Instance.OnQuestCompleted -= OnQuestCompleted;
            QuestManager.Instance.OnObjectiveUpdated -= OnObjectiveUpdated;
            QuestManager.Instance.OnObjectiveCompleted -= OnObjectiveCompleted;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            ToggleQuestUI();
        }
        CheckInventoryState();
    }

    private void CheckInventoryState()
    {
        bool wasInventoryOpen = inventoryIsOpen;
        var inventoryManager = FindObjectOfType<InventoryManager>();
        inventoryIsOpen = inventoryManager != null && inventoryManager.IsInventoryOpen;

        if (inventoryIsOpen && !wasInventoryOpen)
        {
            ForceHideHUD();
        }
        else if (!inventoryIsOpen && wasInventoryOpen && questUIIsOpen)
        {
            ForceShowHUD();
        }
    }

    private void ToggleQuestUI()
    {
        questUIIsOpen = !questUIIsOpen;
        if (inventoryIsOpen)
        {
            questUIIsOpen = true;
            return;
        }
        SetHUDVisible(questUIIsOpen);
    }

    private void ForceHideHUD()
    {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);
        currentAlpha = 0f;
        isVisible = false;
    }

    private void ForceShowHUD()
    {
        if (!questUIIsOpen) return;
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);
        isVisible = true;
        fadeCoroutine = StartCoroutine(FadeHUD(true));
    }

    private void OnGUI()
    {
        if (!isVisible || currentAlpha <= 0.01f) return;

        GUI.color = new Color(1, 1, 1, currentAlpha);

        int contentHeight = CalculateContentHeight();
        int hudWidth = baseHudWidth;
        int hudHeight = Mathf.Max(baseHudHeight, contentHeight);

        Rect hudRect = new Rect(margin, margin, hudWidth, hudHeight);

        DrawHUDBackground(hudRect);

        Rect contentRect = new Rect(hudRect.x + 10, hudRect.y + 8, hudRect.width - 20, hudRect.height - 16);
        GUILayout.BeginArea(contentRect);
        {
            DrawHUDContent();
        }
        GUILayout.EndArea();

        GUI.color = Color.white;
    }

    private int CalculateContentHeight()
    {
        int height = 40;

        height += currentObjectives.Count * objectiveHeight;

        if (currentObjectives.Count > 0) height += 8;

        if (showProgressBar && currentQuest != null) height += 25;

        height += 20;

        return height;
    }

    private void DrawHUDBackground(Rect rect)
    {
        GUI.DrawTexture(rect, backgroundTex);
        Rect borderRect = new Rect(rect.x, rect.y, 4, rect.height);
        GUI.DrawTexture(borderRect, CreateColorTexture(orange500));
    }

    private void DrawHUDContent()
    {
        string titleText = currentQuest != null ?
            $"{GetQuestTypeIcon(currentQuest.questType)} {currentQuest.questName}" :
            "🎯 NO ACTIVE MISSIONS";

        if (currentQuest != null && showOnlyActivePhaseObjectives)
        {
            titleText += $" [Phase {currentPhaseIndex + 1}]";
        }

        GUILayout.Label(titleText, titleStyle);
        GUILayout.Space(4);

        DrawFilteredObjectives();

        if (currentObjectives.Count > 0) GUILayout.Space(4);

        if (showProgressBar && currentQuest != null)
        {
            DrawProgressBar();
            GUILayout.Space(3);
        }

        GUILayout.Label("Press M to hide/show HUD", instructionsStyle);
    }

    private void DrawFilteredObjectives()
    {
        if (currentQuest == null)
        {
            GUILayout.Label("Explore the world or talk to NPCs to find new quests", objectiveStyle);
            return;
        }

        if (currentObjectives.Count == 0)
        {
            GUILayout.Label("✅ All objectives completed! Return to NPC.", completedObjectiveStyle);
            return;
        }

        foreach (var objective in currentObjectives)
        {
            DrawSingleObjective(objective);
        }
    }

    private void DrawSingleObjective(QuestObjective objective)
    {
        GUILayout.BeginHorizontal(GUILayout.Height(objectiveHeight));
        {
            string statusIcon = objective.IsCompleted ? "✅" : "🎯";
            string text = $"{statusIcon} {objective.description}";

            if (objective.type != ObjectiveType.Simple && objective.targetProgress > 1)
            {
                text += $" ({objective.currentProgress}/{objective.targetProgress})";
            }

            GUIStyle style = objective.IsCompleted ? completedObjectiveStyle : objectiveStyle;
            GUILayout.Label(text, style, GUILayout.ExpandWidth(true));
        }
        GUILayout.EndHorizontal();
    }

    private void DrawProgressBar()
    {
        if (currentQuest == null) return;

        float completionPercent = currentQuest.GetCompletionPercentage();
        string progressString = showObjectiveCount ?
            $"{GetCompletedObjectivesCount()}/{currentQuest.objectives.Count} objectives" :
            $"{completionPercent:F0}%";

        GUILayout.BeginHorizontal(GUILayout.Height(16));
        {
            Rect barRect = GUILayoutUtility.GetRect(150, 6);
            GUI.DrawTexture(barRect, progressBgTex);
            Rect fillRect = new Rect(barRect.x, barRect.y, barRect.width * (completionPercent / 100f), barRect.height);
            GUI.DrawTexture(fillRect, progressFillTex);

            GUILayout.Space(5);
            GUILayout.Label(progressString, progressTextStyle, GUILayout.Width(80));
        }
        GUILayout.EndHorizontal();
    }

    private void UpdateFilteredObjectives()
    {
        currentObjectives.Clear();
        if (currentQuest == null) return;

        if (!showOnlyActivePhaseObjectives)
        {
            foreach (var objective in currentQuest.objectives)
            {
                if (objective.isActive)
                    currentObjectives.Add(objective);
            }
            return;
        }

        var activePhaseObjectives = GetCurrentPhaseObjectives();
        foreach (var objective in currentQuest.objectives)
        {
            if (objective.isActive && activePhaseObjectives.Contains(objective.objectiveID))
            {
                currentObjectives.Add(objective);
            }
        }

        Debug.Log($"📋 Filtered objectives: {currentObjectives.Count} in current phase");
    }

    private List<string> GetCurrentPhaseObjectives()
    {
        if (currentQuest == null || !questPhases.ContainsKey(currentQuest.questID))
            return new List<string>();

        var phases = questPhases[currentQuest.questID];
        currentPhaseIndex = 0;

        for (int i = 0; i < phases.Count; i++)
        {
            var phaseObjectiveIDs = phases[i].Split(',');
            bool allCompletedInPhase = true;

            foreach (var objectiveID in phaseObjectiveIDs)
            {
                var objective = currentQuest.GetObjective(objectiveID);
                if (objective != null && !objective.IsCompleted)
                {
                    allCompletedInPhase = false;
                    break;
                }
            }

            if (!allCompletedInPhase)
            {
                currentPhaseIndex = i;
                Debug.Log($"📋 Current phase: {i + 1} for quest {currentQuest.questID}");
                return phaseObjectiveIDs.ToList();
            }
        }

        currentPhaseIndex = phases.Count - 1;
        var lastPhase = phases[phases.Count - 1].Split(',');
        Debug.Log($"📋 All phases completed, showing last phase for {currentQuest.questID}");
        return lastPhase.ToList();
    }

    public void ToggleHUD()
    {
        ToggleQuestUI();
    }

    public void SetHUDVisible(bool visible)
    {
        if (isVisible == visible) return;
        isVisible = visible;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeHUD(visible));
        Debug.Log($"📋 HUD {(visible ? "SHOWN" : "HIDDEN")}");
    }

    private IEnumerator FadeHUD(bool show)
    {
        float targetAlpha = show ? 0.9f : 0f;
        float startAlpha = currentAlpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            currentAlpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
            yield return null;
        }

        currentAlpha = targetAlpha;
    }

    private void OnQuestStarted(Quest quest)
    {
        if (!ShouldDisplayQuest(quest))
        {
            Debug.Log($"📋 HUD: Ignoring quest from different world - {quest.questName}");
            return;
        }

        currentQuest = quest;
        lastPhaseHash = "";
        UpdateFilteredObjectives();

        if (questUIIsOpen && !inventoryIsOpen)
        {
            SetHUDVisible(true);
        }

        Debug.Log($"📋 HUD: Started tracking quest - {quest.questName}");
    }
    private void OnQuestCompleted(Quest quest)
    {
        if (currentQuest == quest)
        {
            var activeQuests = QuestManager.Instance.GetActiveQuests();
            Quest nextQuest = null;

            // Cerca la prossima quest del mondo corrente
            foreach (var activeQuest in activeQuests)
            {
                if (ShouldDisplayQuest(activeQuest))
                {
                    nextQuest = activeQuest;
                    break;
                }
            }

            if (nextQuest != null)
            {
                currentQuest = nextQuest;
                lastPhaseHash = "";
                UpdateFilteredObjectives();
            }
            else
            {
                currentQuest = null;
                currentObjectives.Clear();
            }
        }
    }

    private void OnObjectiveUpdated(Quest quest, QuestObjective objective)
    {
        if (currentQuest == quest)
        {
            CheckForPhaseChange();
        }
    }

    private void OnObjectiveCompleted(Quest quest, QuestObjective objective)
    {
        if (currentQuest == quest)
        {
            CheckForPhaseChange();
            Debug.Log($"✅ HUD: Objective completed - {objective.description}");
        }
    }

    private int GetCompletedObjectivesCount()
    {
        if (currentQuest == null) return 0;

        int completed = 0;
        foreach (var objective in currentQuest.objectives)
        {
            if (objective.IsCompleted)
                completed++;
        }
        return completed;
    }

    private string GetQuestTypeIcon(QuestType type)
    {
        return type switch
        {
            QuestType.Main => "⭐",
            QuestType.Side => "📋",
            QuestType.Tutorial => "🎓",
            QuestType.Collection => "📦",
            QuestType.Exploration => "🗺️",
            _ => "🎯"
        };
    }

    private bool ShouldDisplayQuest(Quest quest)
    {
        if (WorldQuestManager.Instance == null) return true;

        // Mostra solo le quest del mondo corrente
        return WorldQuestManager.Instance.IsCurrentWorldQuest(quest.questID);
    }

    [ContextMenu("Show HUD")]
    public void DebugShowHUD()
    {
        questUIIsOpen = true;
        SetHUDVisible(true);
    }

    [ContextMenu("Hide HUD")]
    public void DebugHideHUD()
    {
        questUIIsOpen = false;
        SetHUDVisible(false);
    }

    [ContextMenu("Test HUD Update")]
    public void TestHUDUpdate()
    {
        if (currentQuest != null)
        {
            UpdateFilteredObjectives();
            Debug.Log($"🧪 HUD updated: {currentObjectives.Count} objectives in current phase");
        }
    }

    [ContextMenu("Force Phase Update")]
    public void ForcePhaseUpdate()
    {
        lastPhaseHash = "";
        CheckForPhaseChange();
        Debug.Log("🧪 Forced phase update");
    }

    [ContextMenu("Debug HUD State")]
    public void DebugHUDState()
    {
        Debug.Log("=== 📋 HUD STATE DEBUG ===");
        Debug.Log($"Visible: {isVisible}");
        Debug.Log($"Current Quest: {(currentQuest != null ? currentQuest.questName : "NONE")}");
        Debug.Log($"Current Phase: {currentPhaseIndex + 1}");
        Debug.Log($"Filtered Objectives Count: {currentObjectives.Count}");
        Debug.Log($"Show Only Active Phase: {showOnlyActivePhaseObjectives}");
        Debug.Log($"Calculated Height: {CalculateContentHeight()}px");

        foreach (var objective in currentObjectives)
        {
            Debug.Log($"  - {objective.description} : Completed={objective.IsCompleted}, Active={objective.isActive}");
        }
    }

    [ContextMenu("Toggle Phase Filtering")]
    public void TogglePhaseFiltering()
    {
        showOnlyActivePhaseObjectives = !showOnlyActivePhaseObjectives;
        lastPhaseHash = "";
        UpdateFilteredObjectives();
        Debug.Log($"🔁 Phase Filtering: {showOnlyActivePhaseObjectives}");
    }

    public bool IsQuestUIOpen => questUIIsOpen;
}