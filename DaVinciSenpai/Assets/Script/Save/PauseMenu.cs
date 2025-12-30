// -----------------------------------------------------------------------------------------
// File: Script/Save/PauseMenu.cs
// Version: beta 1.1.1
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles game pause logic and draws the pause menu using OnGUI.
/// Provides options to Resume, Save, Return to Main Menu, or Quit the game.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    // Singleton instance for global access (PauseMenu.Instance)
    public static PauseMenu Instance { get; private set; }

    [Header("Systems")]
    // Input system reference (disabled while paused)
    [SerializeField] private InputSystem inputSystem;

    // Player movement system reference (disabled while paused)
    [SerializeField] private MovementSystem movementSystem;

    // Camera control system reference (disabled while paused)
    [SerializeField] private CameraSystem cameraSystem;

    [Header("Saving")]
    // Save slot identifier used when saving the game
    [SerializeField] private string saveSlot = "save1";

    [Header("Main Menu")]
    // Name of the main menu scene
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Menu Layout")]
    // Fixed width of the pause menu box
    [SerializeField] private int menuWidth = 420;

    // Minimum height of the pause menu box (auto-expands if content is larger)
    [SerializeField] private int menuHeight = 360;

    // Color palette (brown / gold themed UI)
    private readonly Color brown900 = new Color(32f / 255f, 10f / 255f, 0f / 255f, 1f);
    private readonly Color brown800 = new Color(64f / 255f, 20f / 255f, 0f / 255f, 1f);
    private readonly Color brownTransparent = new Color(64f / 255f, 20f / 255f, 0f / 255f, 0.85f);
    private readonly Color yellow400 = new Color(255f / 255f, 211f / 255f, 136f / 255f, 1f);
    private readonly Color yellowTransparent = new Color(255f / 255f, 211f / 255f, 136f / 255f, 0.8f);
    private readonly Color orange500 = new Color(255f / 255f, 140f / 255f, 0f / 255f, 1f);
    private readonly Color orange600 = new Color(230f / 255f, 122f / 255f, 0f / 255f, 1f);

    // True if the game is currently paused
    private bool isPaused = false;

    private void Awake()
    {
        // Singleton setup: ensure only one PauseMenu exists
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Auto-assign system references if not set via Inspector
        if (inputSystem == null) inputSystem = FindObjectOfType<InputSystem>();
        if (movementSystem == null) movementSystem = FindObjectOfType<MovementSystem>();
        if (cameraSystem == null) cameraSystem = FindObjectOfType<CameraSystem>();
    }

    private void OnEnable()
    {
        // Subscribe to scene load event
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        // Unsubscribe from scene load event
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Rebind system references after a scene change
        if (inputSystem == null) inputSystem = FindObjectOfType<InputSystem>();
        if (movementSystem == null) movementSystem = FindObjectOfType<MovementSystem>();
        if (cameraSystem == null) cameraSystem = FindObjectOfType<CameraSystem>();

        // If we are in the main menu, force the game to be unpaused
        if (IsInMainMenuScene())
        {
            ForceUnpauseForMenu();
        }
    }

    /// <summary>
    /// Checks whether the currently active scene is the main menu.
    /// </summary>
    private bool IsInMainMenuScene()
    {
        if (string.IsNullOrEmpty(mainMenuSceneName)) return false;
        return SceneManager.GetActiveScene().name == mainMenuSceneName;
    }

    private void Update()
    {
        // 🔒 BATTLE MODE LOCK
        // Durante il combattimento il PauseMenu NON deve aprirsi.
        // Questo è necessario perché ESC viene letto tramite Input.GetKeyDown
        // e NON passa dall'InputSystem disattivato dal BattleModeController.
        if (BattleModeController.Instance != null &&
            BattleModeController.Instance.IsBattleMode)
        {
            return;
        }

        // Do not allow pausing while in the main menu
        if (IsInMainMenuScene())
            return;

        // Toggle pause with ESC key
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    /// <summary>
    /// Toggles pause state between paused and resumed.
    /// </summary>
    public void TogglePause()
    {
        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    /// <summary>
    /// Pauses the game: stops time, unlocks cursor, disables gameplay systems.
    /// </summary>
    public void PauseGame()
    {
        // Extra safety: never pause during battle
        if (BattleModeController.Instance != null &&
            BattleModeController.Instance.IsBattleMode)
            return;

        if (IsInMainMenuScene())
            return;

        isPaused = true;
        Time.timeScale = 0f;

        // Unlock cursor for menu interaction
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Disable gameplay systems
        if (inputSystem != null) inputSystem.enabled = false;
        if (movementSystem != null) movementSystem.enabled = false;
        if (cameraSystem != null) cameraSystem.enabled = false;

        Debug.Log("[PauseMenu] Game paused");
    }

    /// <summary>
    /// Resumes the game: restores time, locks cursor, re-enables gameplay systems.
    /// </summary>
    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;

        // Lock cursor for gameplay
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (inputSystem != null) inputSystem.enabled = true;
        if (movementSystem != null) movementSystem.enabled = true;
        if (cameraSystem != null) cameraSystem.enabled = true;

        Debug.Log("[PauseMenu] Game resumed");
    }

    /// <summary>
    /// Forces unpaused state when entering the main menu.
    /// </summary>
    private void ForceUnpauseForMenu()
    {
        isPaused = false;
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (inputSystem != null) inputSystem.enabled = true;
        if (movementSystem != null) movementSystem.enabled = true;
        if (cameraSystem != null) cameraSystem.enabled = true;
    }

    private void OnGUI()
    {
        // Only draw the pause menu when the game is paused
        if (!isPaused)
            return;

        DrawPauseMenu();
    }

    /// <summary>
    /// Draws the pause menu UI using immediate mode GUI.
    /// </summary>
    private void DrawPauseMenu()
    {
        // Layout constants
        float padding = 20f;
        float buttonSpacing = 10f;
        float titleHeight = 40f;
        float infoHeight = 40f;
        float buttonHeight = 40f;
        int buttonCount = 4; // Resume, Save, Main Menu, Quit

        // Calculate required height to avoid cutting off buttons
        float contentHeight = 0f;
        contentHeight += padding;
        contentHeight += titleHeight;
        contentHeight += 10f;
        contentHeight += infoHeight;
        contentHeight += 10f;
        contentHeight += buttonCount * buttonHeight;
        contentHeight += (buttonCount - 1) * buttonSpacing;
        contentHeight += padding;

        float width = menuWidth;
        float height = Mathf.Max(menuHeight, contentHeight);

        // Centered menu rectangle
        Rect rect = new Rect(
            (Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f,
            width,
            height
        );

        // Semi-transparent background
        Color prevColor = GUI.color;
        GUI.color = brownTransparent;
        GUI.Box(rect, GUIContent.none);
        GUI.color = prevColor;

        // Title style
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize = 28,
            fontStyle = FontStyle.Bold,
            richText = true,
            wordWrap = false
        };
        titleStyle.normal.textColor = yellow400;

        // Button style
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            fixedHeight = buttonHeight
        };

        // Info label style
        GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 14,
            wordWrap = true
        };
        labelStyle.normal.textColor = yellowTransparent;

        // Content drawing
        float y = rect.y + padding;

        // Title
        Rect titleRect = new Rect(rect.x, y, rect.width, titleHeight);
        GUI.Label(titleRect, "<b>PAUSED</b>", titleStyle);
        y += titleHeight + 10f;

        // Info text
        Rect infoRect = new Rect(rect.x + padding, y, rect.width - 2 * padding, infoHeight);
        GUI.Label(infoRect, "Game is paused. Use the options below.", labelStyle);
        y += infoHeight + 10f;

        // Buttons layout
        float buttonWidth = rect.width - 2 * padding;
        Rect buttonRect = new Rect(rect.x + padding, y, buttonWidth, buttonHeight);

        // Resume button
        GUI.backgroundColor = orange500;
        if (GUI.Button(buttonRect, "Resume", buttonStyle))
        {
            ResumeGame();
        }

        // Save button
        y += buttonStyle.fixedHeight + buttonSpacing;
        buttonRect.y = y;
        GUI.backgroundColor = yellow400;
        if (GUI.Button(buttonRect, "Save Game", buttonStyle))
        {
            HandleSaveGame();
        }

        // Return to Main Menu button
        y += buttonStyle.fixedHeight + buttonSpacing;
        buttonRect.y = y;
        GUI.backgroundColor = brown800;
        if (GUI.Button(buttonRect, "Return to Main Menu", buttonStyle))
        {
            HandleReturnToMainMenu();
        }

        // Quit Game button
        y += buttonStyle.fixedHeight + buttonSpacing;
        buttonRect.y = y;
        GUI.backgroundColor = orange600;
        if (GUI.Button(buttonRect, "Quit Game", buttonStyle))
        {
            Debug.Log("🚪 Quit pressed (stop play mode in editor / quit in build)");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
            Application.Quit();
        }

        // Reset GUI color
        GUI.backgroundColor = Color.white;
    }

    /// <summary>
    /// Handles the Save Game button logic.
    /// </summary>
    private void HandleSaveGame()
    {
        Debug.Log("[PauseMenu] Save requested");

        if (GameSaveManager.Instance != null)
        {
            GameSaveManager.Instance.SaveGame(saveSlot);
        }
        else
        {
            // This error indicates that no GameSaveManager exists in the scene
            Debug.LogError("❌ GameSaveManager.Instance is null - cannot save game. Ensure a GameSaveManager exists in the scene.");
        }
    }

    /// <summary>
    /// Handles returning to the main menu scene.
    /// </summary>
    private void HandleReturnToMainMenu()
    {
        Debug.Log("[PauseMenu] Return to Main Menu requested");

        isPaused = false;
        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (inputSystem != null) inputSystem.enabled = true;
        if (movementSystem != null) movementSystem.enabled = true;
        if (cameraSystem != null) cameraSystem.enabled = true;

        if (string.IsNullOrEmpty(mainMenuSceneName))
        {
            Debug.LogError("❌ mainMenuSceneName is empty. Assign it in the inspector.");
            return;
        }

        // Use loading screen if available, otherwise load directly
        if (LoadingScreenUI.Instance != null)
        {
            LoadingScreenUI.Instance.LoadSceneWithLoading(mainMenuSceneName);
        }
        else
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
