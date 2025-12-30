// -----------------------------------------------------------------------------------------
// File: Script/Save/GameSessionManager.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Central game session manager. Coordinates the lifecycle of a game session,
/// handling scene loading, creation/cleanup of temporary files, and resetting
/// manager states between different sessions.
/// Implements the Singleton pattern to ensure a single global instance.
/// </summary>
public class GameSessionManager : MonoBehaviour
{
    /// <summary>
    /// Singleton instance of GameSessionManager.
    /// Provides global access to the session manager.
    /// </summary>
    public static GameSessionManager Instance { get; private set; }

    [Header("Scene Configuration")]
    /// <summary>
    /// Name of the main menu scene used for returning to the main menu.
    /// </summary>
    [SerializeField] private string mainMenuScene = "MainMenu";

    /// <summary>
    /// Array of scene names that are considered part of the actual gameplay.
    /// Used to determine session boundaries.
    /// </summary>
    [SerializeField] private string[] gameScenes = { "Tutorial", "DarkWorld", "MonaLisaWorld", "LabyrinthWorld" };

    [Header("Session Settings")]
    /// <summary>
    /// If true, automatically cleans temporary files when returning to the main menu.
    /// </summary>
    [SerializeField] private bool autoCleanOnMenuReturn = true;

    /// <summary>
    /// Flag indicating whether the player is currently in an active game session.
    /// </summary>
    private bool isInGameSession = false;

    /// <summary>
    /// Name of the currently loaded scene. Tracks scene transitions.
    /// </summary>
    private string currentSceneName = "";

    /// <summary>
    /// Initializes the singleton instance and sets up scene loading listeners.
    /// Called when the GameObject is first instantiated.
    /// </summary>
    private void Awake()
    {
        // Singleton pattern implementation
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Subscribe to scene loading events to track scene transitions
        SceneManager.sceneLoaded += OnSceneLoaded;
        currentSceneName = SceneManager.GetActiveScene().name;

        Debug.Log("🎮 GameSessionManager initialized");
        Debug.Log($"📁 Current scene: {currentSceneName}");
    }

    /// <summary>
    /// Initializes session state based on the starting scene.
    /// Called after Awake() when the GameObject starts.
    /// </summary>
    private void Start()
    {
        // Check initial state
        if (IsGameScene(currentSceneName))
        {
            StartGameSession();
        }
        else if (currentSceneName == mainMenuScene)
        {
            EndGameSession();
        }
    }

    /// <summary>
    /// Event handler for scene loading. Manages session state transitions
    /// when moving between main menu and game scenes.
    /// </summary>
    /// <param name="scene">The loaded scene data.</param>
    /// <param name="mode">The mode used to load the scene (Single, Additive).</param>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string newSceneName = scene.name;

        Debug.Log($"🔄 Scene loaded: {newSceneName} (Previous: {currentSceneName})");

        // If returning to main menu from a game scene
        if (newSceneName == mainMenuScene && IsGameScene(currentSceneName))
        {
            Debug.Log("🏠 Returning to main menu from game scene");
            if (autoCleanOnMenuReturn)
            {
                EndGameSession();
            }
            isInGameSession = false;
        }
        // If entering a game scene
        else if (IsGameScene(newSceneName) && !isInGameSession)
        {
            Debug.Log("🎮 Entering game scene");
            StartGameSession();
            isInGameSession = true;
        }
        // If switching between game scenes
        else if (IsGameScene(newSceneName) && IsGameScene(currentSceneName))
        {
            Debug.Log("🌍 Switching between game scenes");
            // Keep the session active
        }

        currentSceneName = newSceneName;
    }

    /// <summary>
    /// Determines if a given scene name is considered a game scene.
    /// Uses the configured gameScenes array for comparison.
    /// </summary>
    /// <param name="sceneName">Name of the scene to check.</param>
    /// <returns>True if the scene is a game scene, false otherwise.</returns>
    private bool IsGameScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return false;

        foreach (string gameScene in gameScenes)
        {
            // Allows for partial matches (scene variants)
            if (sceneName.Contains(gameScene) || sceneName == gameScene)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Initializes a new game session. Called when entering any game scene.
    /// Sets up temporary files and prepares save systems for the session.
    /// </summary>
    private void StartGameSession()
    {
        Debug.Log("🚀 Starting game session - preparing temporary files");

        // Ensure QuestSaveSystem is in temporary mode
        if (QuestSaveSystem.Instance != null)
        {
            // Use reflection to set temporary mode (accessing private field)
            var field = QuestSaveSystem.Instance.GetType().GetField("isTemporaryFile",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(QuestSaveSystem.Instance, true);
            }

            // Delete any previous temporary files
            var method = QuestSaveSystem.Instance.GetType().GetMethod("DeleteTemporarySave");
            if (method != null)
            {
                method.Invoke(QuestSaveSystem.Instance, null);
            }
        }

        // Clean up any other temporary files
        CleanTemporaryFiles();

        Debug.Log("✅ Game session started");
    }

    /// <summary>
    /// Ends the current game session. Called when returning to main menu.
    /// Cleans up temporary files and resets manager states.
    /// </summary>
    private void EndGameSession()
    {
        Debug.Log("🏁 Ending game session - cleaning temporary files");

        // Delete all temporary files
        CleanTemporaryFiles();

        // Reset manager states
        ResetQuestManagerState();

        isInGameSession = false;
        Debug.Log("✅ Game session ended and cleaned");
    }

    /// <summary>
    /// Deletes all known temporary save files from the persistent data path.
    /// Prevents accumulation of temporary data between sessions.
    /// </summary>
    private void CleanTemporaryFiles()
    {
        // List of known temporary file names
        string[] tempFiles = {
            "quest_temp.json",
            "game_temp.json",
            "session_temp.json"
        };

        foreach (string tempFile in tempFiles)
        {
            string filePath = Path.Combine(Application.persistentDataPath, tempFile);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                Debug.Log($"🗑️ Deleted temporary file: {tempFile}");
            }
        }
    }

    /// <summary>
    /// Resets the QuestManager's internal state to default values.
    /// Uses reflection to access private fields and reset quest progress.
    /// </summary>
    private void ResetQuestManagerState()
    {
        if (QuestManager.Instance == null)
        {
            Debug.LogWarning("⚠️ QuestManager not found - cannot reset quest state");
            return;
        }

        // Use reflection to access and reset internal lists
        var activeQuestsField = typeof(QuestManager).GetField("activeQuests",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var completedQuestsField = typeof(QuestManager).GetField("completedQuests",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var questDatabaseField = typeof(QuestManager).GetField("questDatabase",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        // Reset active quests list
        if (activeQuestsField != null)
        {
            activeQuestsField.SetValue(QuestManager.Instance, new List<Quest>());
            Debug.Log("🧹 Active quests list reset");
        }

        // Reset completed quests list
        if (completedQuestsField != null)
        {
            completedQuestsField.SetValue(QuestManager.Instance, new List<Quest>());
            Debug.Log("🧹 Completed quests list reset");
        }

        // Maintain quest database but reset individual quest states
        if (questDatabaseField != null)
        {
            var questDatabase = (Dictionary<string, Quest>)questDatabaseField.GetValue(QuestManager.Instance);
            if (questDatabase != null)
            {
                foreach (var quest in questDatabase.Values)
                {
                    quest.status = QuestStatus.NotStarted;
                    foreach (var objective in quest.objectives)
                    {
                        objective.currentProgress = 0;
                        objective.isActive = false;
                        objective.wasNotified = false;
                    }
                }
                Debug.Log($"🧹 Reset states of {questDatabase.Count} quests in database");
            }
        }
    }

    /// <summary>
    /// Public method to start a completely new game from scratch.
    /// Performs full cleanup and loads the first game scene.
    /// </summary>
    public void StartNewGame()
    {
        Debug.Log("🎮 Starting new game - full reset");

        // 1. Clean temporary files
        CleanTemporaryFiles();

        // 2. Reset managers
        ResetQuestManagerState();

        // 3. Delete persistent saves if needed
        // (Commented for safety - enable if you want to delete existing saves)
        // DeleteAllSaves();

        // 4. Load the initial scene
        if (gameScenes.Length > 0)
        {
            Debug.Log($"🌍 Loading scene: {gameScenes[0]}");
            SceneManager.LoadScene(gameScenes[0]);
        }
        else
        {
            Debug.LogError("❌ No game scenes configured!");
        }
    }

    /// <summary>
    /// Loads an existing game from a save slot.
    /// Relies on GameSaveManager for the actual loading process.
    /// </summary>
    /// <param name="slotId">Identifier of the save slot to load from.</param>
    public void LoadExistingGame(string slotId = "save1")
    {
        Debug.Log($"📂 Loading existing game: {slotId}");

        // Loading will automatically handle quest restoration through GameSaveManager
        if (GameSaveManager.Instance != null)
        {
            GameSaveManager.Instance.LoadGame(slotId);
        }
        else
        {
            Debug.LogError("❌ GameSaveManager not found!");
        }
    }

    /// <summary>
    /// Returns to the main menu, ending the current session.
    /// </summary>
    public void ReturnToMainMenu()
    {
        Debug.Log("🏠 Returning to main menu");

        // End the current game session
        EndGameSession();

        // Load the main menu
        if (!string.IsNullOrEmpty(mainMenuScene))
        {
            SceneManager.LoadScene(mainMenuScene);
        }
        else
        {
            Debug.LogError("❌ mainMenuScene not configured!");
        }
    }

    /// <summary>
    /// Deletes all save files from the persistent data path.
    /// WARNING: This permanently removes all player progress.
    /// </summary>
    private void DeleteAllSaves()
    {
        string[] saveFiles = Directory.GetFiles(Application.persistentDataPath, "*.json");

        Debug.Log($"🗑️ Deleting {saveFiles.Length} save files...");

        foreach (string file in saveFiles)
        {
            string fileName = Path.GetFileName(file);
            // Don't delete configuration or settings files
            if (!fileName.Contains("config") && !fileName.Contains("settings"))
            {
                File.Delete(file);
                Debug.Log($"🗑️ Deleted: {fileName}");
            }
        }
    }

    /// <summary>
    /// Cleans up scene loading event subscription when the GameObject is destroyed.
    /// </summary>
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    // ============================================================================
    // DEBUG AND EDITOR UTILITIES
    // ============================================================================

    /// <summary>
    /// Debug method to display current session state in the console.
    /// Can be called from Unity's Context Menu.
    /// </summary>
    [ContextMenu("Debug Session State")]
    public void DebugSessionState()
    {
        Debug.Log("=== 🎮 GAME SESSION STATE ===");
        Debug.Log($"Is in game session: {isInGameSession}");
        Debug.Log($"Current scene: {currentSceneName}");
        Debug.Log($"Main menu scene: {mainMenuScene}");
        Debug.Log($"Game scenes configured: {gameScenes.Length}");

        // Check temporary files
        string tempPath = Path.Combine(Application.persistentDataPath, "quest_temp.json");
        Debug.Log($"Temporary quest file exists: {File.Exists(tempPath)}");

        // Check persistent saves
        string[] saveFiles = Directory.GetFiles(Application.persistentDataPath, "save*.json");
        Debug.Log($"Persistent save files: {saveFiles.Length}");

        // Check QuestManager state
        if (QuestManager.Instance != null)
        {
            Debug.Log($"QuestManager: {QuestManager.Instance.GetActiveQuests().Count} active, " +
                     $"{QuestManager.Instance.GetCompletedQuests().Count} completed");
        }
    }

    /// <summary>
    /// Editor utility to simulate starting a new game.
    /// </summary>
    [ContextMenu("Simulate New Game")]
    public void SimulateNewGame()
    {
        StartNewGame();
    }

    /// <summary>
    /// Editor utility to simulate returning to the main menu.
    /// </summary>
    [ContextMenu("Simulate Return to Menu")]
    public void SimulateReturnToMenu()
    {
        ReturnToMainMenu();
    }

    /// <summary>
    /// Lists all files in the persistent data path for debugging purposes.
    /// </summary>
    [ContextMenu("Check All Files")]
    public void CheckAllFiles()
    {
        string[] allFiles = Directory.GetFiles(Application.persistentDataPath);

        Debug.Log("=== 📁 ALL FILES IN PERSISTENT DATA PATH ===");
        foreach (string file in allFiles)
        {
            FileInfo info = new FileInfo(file);
            Debug.Log($"{info.Name} - Size: {info.Length} bytes - Created: {info.CreationTime}");
        }
        Debug.Log($"Total files: {allFiles.Length}");
    }

    /// <summary>
    /// Forces cleanup of all temporary files regardless of session state.
    /// Useful for debugging file-related issues.
    /// </summary>
    [ContextMenu("Force Clean Temporary Files")]
    public void ForceCleanTemporaryFiles()
    {
        CleanTemporaryFiles();
        Debug.Log("🧹 Temporary files forcefully cleaned");
    }
}