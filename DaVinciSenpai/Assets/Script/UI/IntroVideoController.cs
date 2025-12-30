// -----------------------------------------------------------------------------------------
// File: Script/UI/IntroVideoController.cs
// Version: 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// If you use the New Input System, ensure the ENABLE_INPUT_SYSTEM define is enabled
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Controls an intro video and transitions to the menu scene when the video ends
/// or when the player holds the skip key for a configurable amount of time.
/// Also draws an optional OnGUI "hold to skip" hint + progress bar.
/// </summary>
public class IntroVideoController : MonoBehaviour
{
    [Header("Scene Settings")]
    // Scene name to load when the intro ends or is skipped
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Skip Settings")]
    // Key used for skipping when using the legacy (old) Input system
    [SerializeField] private KeyCode legacySkipKey = KeyCode.Space;

    // How long the key must be held (seconds) before skipping
    [SerializeField] private float holdTimeToSkip = 2.0f;

    // Enables extra debug logs while holding the skip key
    [SerializeField] private bool showDebugSkip = false;

    [Header("OnGUI Settings")]
    // Enables the on-screen "hold to skip" label and progress bar
    [SerializeField] private bool showSkipGui = true;

    // Font size used for the OnGUI label
    [SerializeField] private int guiFontSize = 22;

    // Distance from bottom edge of the screen for the label placement
    [SerializeField] private int guiBottomOffset = 40;

    // Cached reference to the VideoPlayer component
    private VideoPlayer videoPlayer;

    // Accumulated time the skip key has been held down
    private float holdTimer = 0f;

    // Prevents double transitions (video end + skip, or multiple calls)
    private bool hasEndedOrSkipped = false;

    // Tracks whether the skip key is currently pressed (used for UI feedback)
    private bool isKeyCurrentlyPressed = false;

    private void Awake()
    {
        // Find VideoPlayer on this GameObject, or fallback to children
        videoPlayer = GetComponent<VideoPlayer>();
        if (videoPlayer == null)
            videoPlayer = GetComponentInChildren<VideoPlayer>();

        // If no VideoPlayer exists, log an error and stop initializing
        if (videoPlayer == null)
        {
            Debug.LogError("IntroVideoController: No VideoPlayer found!");
            return;
        }

        // Subscribe to the "video finished" event
        videoPlayer.loopPointReached += OnVideoEndReached;
    }

    private void Update()
    {
        // If we've already ended/skipped, ignore further input
        if (hasEndedOrSkipped) return;

        // Safety guard in case VideoPlayer was not found/assigned
        if (videoPlayer == null) return;

        // Check whether the skip key is currently pressed (new or legacy input)
        isKeyCurrentlyPressed = IsSkipKeyPressed();

        if (isKeyCurrentlyPressed)
        {
            // Accumulate hold time while key is pressed
            holdTimer += Time.deltaTime;

            // Optional debug output showing hold progress
            if (showDebugSkip)
                Debug.Log($"[IntroVideoController] Hold skip: {holdTimer:0.00}/{holdTimeToSkip}");

            // If hold time threshold reached, skip to menu
            if (holdTimer >= holdTimeToSkip)
            {
                SkipToMenu();
            }
        }
        else
        {
            // Reset hold timer when key is released
            holdTimer = 0f;
        }
    }

    /// <summary>
    /// Checks if the skip key is currently pressed.
    /// Uses the New Input System if ENABLE_INPUT_SYSTEM is defined; otherwise uses legacy Input.
    /// </summary>
    private bool IsSkipKeyPressed()
    {
        // New Input System path
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            // "Hold" detection (true while pressed)
            return Keyboard.current.spaceKey.isPressed;
        }
#endif

        // Legacy Input System path
        return Input.GetKey(legacySkipKey);
    }

    /// <summary>
    /// Called automatically when the video reaches its end (loop point).
    /// </summary>
    private void OnVideoEndReached(VideoPlayer vp)
    {
        // Prevent double execution
        if (hasEndedOrSkipped) return;

        Debug.Log("[IntroVideoController] Video ended, going to menu...");
        GoToMenu();
    }

    /// <summary>
    /// Skips the intro video and transitions to the menu.
    /// </summary>
    private void SkipToMenu()
    {
        // Prevent double execution
        if (hasEndedOrSkipped) return;

        hasEndedOrSkipped = true;

        Debug.Log("[IntroVideoController] Video skipped, going to menu...");
        GoToMenu();
    }

    /// <summary>
    /// Loads the menu scene defined by menuSceneName.
    /// </summary>
    private void GoToMenu()
    {
        Debug.Log($"[IntroVideoController] Loading menu scene: {menuSceneName}");
        SceneManager.LoadScene(menuSceneName);

        // Note: if you later want to use a loading screen (LoadingScreenUI),
        // you could insert that logic here.
    }

    // ─────────────────────────────────────────────────────────────
    //                    ONGUI: "HOLD SPACE" UI
    // ─────────────────────────────────────────────────────────────

    private void OnGUI()
    {
        // Skip drawing UI if disabled or if we already ended/skipped
        if (!showSkipGui) return;
        if (hasEndedOrSkipped) return;

        // Compute progress ratio (0..1) for hold-to-skip
        float progress01 = Mathf.Clamp01(holdTimer / holdTimeToSkip);

        // Build label style
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.alignment = TextAnchor.MiddleCenter;
        style.fontSize = guiFontSize;
        style.richText = true; // allows <b> and rich text
        style.normal.textColor = isKeyCurrentlyPressed ? Color.yellow : Color.white;

        // Bottom-center label rectangle
        float width = 600f;
        float height = 40f;
        Rect rect = new Rect(
            (Screen.width - width) * 0.5f,
            Screen.height - height - guiBottomOffset,
            width,
            height
        );

        // Label text: show percent only while holding the key
        if (!isKeyCurrentlyPressed)
        {
            GUI.Label(rect, "Keep <b>SPACE</b> pressed to skip", style);
        }
        else
        {
            int percent = Mathf.RoundToInt(progress01 * 100f);
            GUI.Label(rect, $"Keep <b>SPACE</b> pressed to skip ({percent}%)", style);
        }

        // Optional small progress bar below the text
        float barWidth = 300f;
        float barHeight = 8f;
        Rect barBgRect = new Rect(
            (Screen.width - barWidth) * 0.5f,
            rect.yMax + 5f,
            barWidth,
            barHeight
        );

        // Draw bar background (semi-transparent)
        Color oldColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.3f);
        GUI.Box(barBgRect, GUIContent.none);

        // Draw bar fill based on progress
        GUI.color = isKeyCurrentlyPressed ? Color.yellow : Color.white;
        Rect barFillRect = new Rect(
            barBgRect.x,
            barBgRect.y,
            barBgRect.width * progress01,
            barBgRect.height
        );
        GUI.Box(barFillRect, GUIContent.none);

        // Restore GUI color
        GUI.color = oldColor;
    }
}
