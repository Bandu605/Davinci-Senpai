// -----------------------------------------------------------------------------------------
// File: Script/Save/SaveCoordinator.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections;

/// <summary>
/// Central coordinator responsible for saving and loading all game systems.
/// Acts as a single entry point for manual saves, loads, and optional auto-save.
/// </summary>
public class SaveCoordinator : MonoBehaviour
{
    // Singleton instance for global access (SaveCoordinator.Instance)
    public static SaveCoordinator Instance { get; private set; }

    [Header("Auto Save Settings")]
    // Enables or disables automatic saving
    [SerializeField] private bool enableAutoSave = false;

    // Time interval (in seconds) between auto-saves
    [SerializeField] private float autoSaveInterval = 300f; // 5 minutes

    // Internal timer used to track auto-save intervals
    private float autoSaveTimer = 0f;

    private void Awake()
    {
        // Singleton setup: ensure only one SaveCoordinator exists
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Debug.Log("[SaveCoordinator] Initialized");
    }

    private void Update()
    {
        // Handle auto-save timing if enabled
        if (enableAutoSave)
        {
            autoSaveTimer += Time.deltaTime;

            // Trigger auto-save when interval is reached
            if (autoSaveTimer >= autoSaveInterval)
            {
                autoSaveTimer = 0f;
                AutoSave();
            }
        }
    }

    /// <summary>
    /// Saves all relevant game data using the specified save slot.
    /// </summary>
    /// <param name="slotId">Save slot identifier</param>
    public void SaveEverything(string slotId = "save1")
    {
        StartCoroutine(SaveEverythingRoutine(slotId));
    }

    /// <summary>
    /// Coroutine that performs the full save process.
    /// </summary>
    private IEnumerator SaveEverythingRoutine(string slotId)
    {
        Debug.Log($"💾 [SaveCoordinator] Saving everything to slot: {slotId}");

        // Save main game data
        if (GameSaveManager.Instance != null)
        {
            GameSaveManager.Instance.SaveGame(slotId);
        }
        else
        {
            Debug.LogError("❌ GameSaveManager.Instance is null!");
        }

        // Small delay to allow systems to complete save operations
        yield return new WaitForSeconds(0.2f);

        Debug.Log("✅ [SaveCoordinator] Save completed!");
    }

    /// <summary>
    /// Loads all relevant game data from the specified save slot.
    /// </summary>
    /// <param name="slotId">Save slot identifier</param>
    public void LoadEverything(string slotId = "save1")
    {
        StartCoroutine(LoadEverythingRoutine(slotId));
    }

    /// <summary>
    /// Coroutine that performs the full load process.
    /// </summary>
    private IEnumerator LoadEverythingRoutine(string slotId)
    {
        Debug.Log($"📂 [SaveCoordinator] Loading everything from slot: {slotId}");

        // Load main game data
        if (GameSaveManager.Instance != null)
        {
            GameSaveManager.Instance.LoadGame(slotId);
        }
        else
        {
            Debug.LogError("❌ GameSaveManager.Instance is null!");
        }

        // Wait to allow load operations and scene initialization
        yield return new WaitForSeconds(1f);

        Debug.Log("✅ [SaveCoordinator] Load completed!");
    }

    /// <summary>
    /// Performs an automatic save using a dedicated autosave slot.
    /// </summary>
    private void AutoSave()
    {
        if (GameSaveManager.Instance != null)
        {
            Debug.Log("🤖 Auto-saving game...");
            GameSaveManager.Instance.SaveGame("autosave");
        }
    }

    // -----------------------------
    // DEBUG / CONTEXT MENU UTILITIES
    // -----------------------------

    /// <summary>
    /// Context menu command to test saving from the editor.
    /// </summary>
    [ContextMenu("Test Save")]
    public void TestSave()
    {
        SaveEverything("save1");
    }

    /// <summary>
    /// Context menu command to test loading from the editor.
    /// </summary>
    [ContextMenu("Test Load")]
    public void TestLoad()
    {
        LoadEverything("save1");
    }

    /// <summary>
    /// Checks whether a save file exists on disk and logs detailed info.
    /// </summary>
    [ContextMenu("Check Save Exists")]
    public void CheckSaveExists()
    {
        // Build save file path
        string path = System.IO.Path.Combine(Application.persistentDataPath, "save1.json");
        bool exists = System.IO.File.Exists(path);

        Debug.Log($"📂 Save file exists: {exists}");
        Debug.Log($"📂 Path: {path}");

        if (exists)
        {
            // Read raw JSON for inspection
            string json = System.IO.File.ReadAllText(path);
            Debug.Log($"📂 File size: {json.Length} bytes");

            try
            {
                // Deserialize save data
                SaveData data = JsonUtility.FromJson<SaveData>(json);

                if (data != null)
                {
                    Debug.Log($"📂 Data info:");
                    Debug.Log($"  - Scene: {data.currentSceneName}");
                    Debug.Log($"  - Player position: ({data.player.posX}, {data.player.posY}, {data.player.posZ})");
                    Debug.Log($"  - Quests: {data.quests?.Count ?? 0}");
                    Debug.Log($"  - Inventory items: {data.playerInventory?.items?.Count ?? 0}");
                    Debug.Log($"  - World objects: {data.spawnedObjects?.Count ?? 0}");

                    // Quest data is stored in data.quests
                    if (data.quests != null && data.quests.Count > 0)
                    {
                        foreach (var quest in data.quests)
                        {
                            Debug.Log($"  - Quest ID: {quest.questID}, Status: {quest.status}");

                            if (quest.objectives != null && quest.objectives.Count > 0)
                            {
                                foreach (var objective in quest.objectives)
                                {
                                    Debug.Log(
                                        $"    * Objective: {objective.objectiveID}, " +
                                        $"Progress: {objective.currentProgress}, " +
                                        $"Active: {objective.isActive}"
                                    );
                                }
                            }
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"❌ Error reading save file: {e.Message}");
            }
        }
    }

    /// <summary>
    /// Deletes the save file from disk (editor/debug utility).
    /// </summary>
    [ContextMenu("Delete Save File")]
    public void DeleteSaveFile()
    {
        string path = System.IO.Path.Combine(Application.persistentDataPath, "save1.json");

        if (System.IO.File.Exists(path))
        {
            System.IO.File.Delete(path);
            Debug.Log("🗑️ Save file deleted");
        }
        else
        {
            Debug.Log("⚠️ No save file to delete");
        }
    }
}
