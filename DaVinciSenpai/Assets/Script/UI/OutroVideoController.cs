// -----------------------------------------------------------------------------------------
// File: Script/UI/OutroVideoController.cs
// Version: 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Controls the playback and behavior of outro/cutscene videos.
/// Handles video playback, user input for skipping/pausing, and scene transitions
/// after video completion. Provides visual feedback through OnGUI elements.
/// </summary>
public class OutroVideoController : MonoBehaviour
{
    [Header("Scene Settings")]
    /// <summary>
    /// Name of the scene to load after video completion or when skipping.
    /// Typically the main menu scene.
    /// </summary>
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Video Settings")]
    /// <summary>
    /// Automatically start video playback when the controller initializes.
    /// </summary>
    [SerializeField] private bool autoPlay = true;

    /// <summary>
    /// If true, waits for user input after video ends before returning to menu.
    /// If false, automatically transitions to menu immediately after video ends.
    /// </summary>
    [SerializeField] private bool waitForUserInputToReturn = false; // Attiva se vuoi che l'utente debba premere un tasto dopo il video

    /// <summary>
    /// Key that must be pressed to return to menu when waitForUserInputToReturn is true.
    /// </summary>
    [SerializeField] private KeyCode returnKey = KeyCode.Space;

    /// <summary>
    /// Key that can be pressed to skip the video before it finishes.
    /// </summary>
    [SerializeField] private KeyCode skipKey = KeyCode.Escape;

    /// <summary>
    /// Whether the video can be skipped before completion.
    /// Prevents accidental skipping during important story moments.
    /// </summary>
    [SerializeField] private bool allowSkip = false; // Permetti di saltare il video prima che finisca

    [Header("OnGUI Settings")]
    /// <summary>
    /// Enables/disables the progress GUI display during video playback.
    /// </summary>
    [SerializeField] private bool showProgressGui = true;

    /// <summary>
    /// Font size for the status message displayed on screen.
    /// </summary>
    [SerializeField] private int guiFontSize = 20;

    /// <summary>
    /// Text color for the GUI elements.
    /// </summary>
    [SerializeField] private Color guiColor = Color.white;

    /// <summary>
    /// Reference to the VideoPlayer component controlling video playback.
    /// </summary>
    private VideoPlayer videoPlayer;

    /// <summary>
    /// Flag indicating whether the video has finished playing.
    /// </summary>
    private bool videoEnded = false;

    /// <summary>
    /// Flag indicating whether the video is currently skippable.
    /// Used with a delay to prevent accidental immediate skipping.
    /// </summary>
    private bool isSkippable = false;

    /// <summary>
    /// Current status message displayed to the user.
    /// Updates based on video state and user input requirements.
    /// </summary>
    private string statusMessage = "";

    /// <summary>
    /// Initializes video player references and sets up event listeners.
    /// Called when the GameObject is first instantiated.
    /// </summary>
    private void Awake()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.StopMusicImmediate();
        }

        // Find the VideoPlayer component
        videoPlayer = GetComponent<VideoPlayer>();
        if (videoPlayer == null)
            videoPlayer = GetComponentInChildren<VideoPlayer>();

        if (videoPlayer == null)
        {
            Debug.LogError("OutroVideoController: No VideoPlayer found!");
            LoadMenu();
            return;
        }

        // Configure the VideoPlayer
        videoPlayer.playOnAwake = autoPlay;

        // Add listener for video completion
        videoPlayer.loopPointReached += OnVideoEnded;

        // Initialize status message
        UpdateStatusMessage();

        Debug.Log("OutroVideoController: Initialized. Video playing...");
    }

    /// <summary>
    /// Starts video playback and sets up skip availability with delay.
    /// Called after Awake when the GameObject starts.
    /// </summary>
    private void Start()
    {
        // Wait one frame to ensure video is ready
        if (autoPlay && videoPlayer != null && !videoPlayer.isPlaying)
        {
            videoPlayer.Play();
            Debug.Log("OutroVideoController: Starting video playback...");
        }

        // Set timer to make video skippable (after 3 seconds)
        if (allowSkip)
        {
            Invoke(nameof(EnableSkip), 3f);
        }
    }

    /// <summary>
    /// Handles user input and updates status messages every frame.
    /// </summary>
    private void Update()
    {
        if (videoPlayer == null) return;

        // Check for user input
        HandleUserInput();

        // Update status message
        UpdateStatusMessage();
    }

    /// <summary>
    /// Processes user keyboard input for video control.
    /// Handles both skipping and post-video confirmation inputs.
    /// </summary>
    private void HandleUserInput()
    {
        // If video has ended and we're waiting for user input to return
        if (videoEnded && waitForUserInputToReturn)
        {
            if (Input.GetKeyDown(returnKey))
            {
                Debug.Log("OutroVideoController: Confirmation input received, returning to menu...");
                LoadMenu();
            }
        }

        // If allowed, skip the video
        if (allowSkip && isSkippable && Input.GetKeyDown(skipKey))
        {
            Debug.Log("OutroVideoController: Video skipped by user");
            LoadMenu();
        }
    }

    /// <summary>
    /// Event handler called when the video reaches its end.
    /// Manages the transition to the next scene or waits for user input.
    /// </summary>
    /// <param name="vp">The VideoPlayer that finished playing.</param>
    private void OnVideoEnded(VideoPlayer vp)
    {
        if (videoEnded) return;

        videoEnded = true;
        Debug.Log("OutroVideoController: Video ended");

        if (!waitForUserInputToReturn)
        {
            // Automatically return to menu
            Debug.Log("OutroVideoController: Automatically returning to menu...");
            LoadMenu();
        }
        else
        {
            Debug.Log("OutroVideoController: Waiting for user input to return to menu...");
        }
    }

    /// <summary>
    /// Enables video skipping after the initial delay.
    /// Prevents accidental immediate skipping when the video starts.
    /// </summary>
    private void EnableSkip()
    {
        isSkippable = true;
        Debug.Log("OutroVideoController: Video now skippable (press ESC)");
    }

    /// <summary>
    /// Updates the status message based on current video state and configuration.
    /// Provides informative feedback to the player about what's happening.
    /// </summary>
    private void UpdateStatusMessage()
    {
        if (videoPlayer == null)
        {
            statusMessage = "Video Player not found";
            return;
        }

        if (videoEnded)
        {
            if (waitForUserInputToReturn)
            {
                statusMessage = $"Press {returnKey} to return to menu";
            }
            else
            {
                statusMessage = "Returning to menu...";
            }
        }
        else if (videoPlayer.isPlaying)
        {
            double progress = videoPlayer.time / videoPlayer.length;
            int percentage = Mathf.RoundToInt((float)progress * 100f);

            if (allowSkip && isSkippable)
            {
                statusMessage = $"Video playing: {percentage}% (Press {skipKey} to skip)";
            }
            else
            {
                statusMessage = $"Video playing: {percentage}%";
            }
        }
        else
        {
            statusMessage = "Video loading...";
        }
    }

    /// <summary>
    /// Loads the specified menu scene.
    /// Called after video completion or when the user skips.
    /// </summary>
    private void LoadMenu()
    {
        Debug.Log($"OutroVideoController: Loading menu scene: {menuSceneName}");
        SceneManager.LoadScene(menuSceneName);
    }

    /// <summary>
    /// Public method to force loading of the menu scene.
    /// Useful for UI button callbacks or other external triggers.
    /// </summary>
    public void ForceLoadMenu()
    {
        Debug.Log("OutroVideoController: Forcing menu load");
        LoadMenu();
    }

    // ============================================================================
    // ONGUI: PROGRESS INFORMATION DISPLAY
    // ============================================================================

    /// <summary>
    /// Renders GUI elements on screen to show video progress and instructions.
    /// Uses Unity's immediate mode GUI system for simplicity.
    /// </summary>
    private void OnGUI()
    {
        if (!showProgressGui || string.IsNullOrEmpty(statusMessage)) return;

        // Create and configure the GUI style
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.alignment = TextAnchor.MiddleCenter;
        style.fontSize = guiFontSize;
        style.normal.textColor = guiColor;
        style.wordWrap = true;

        // Calculate position (top center of screen)
        float width = 800f;
        float height = 40f;
        Rect rect = new Rect(
            (Screen.width - width) * 0.5f,
            20f, // Distance from top edge
            width,
            height
        );

        // Draw the status message
        GUI.Label(rect, statusMessage, style);

        // If video is playing, also show a progress bar
        if (videoPlayer != null && videoPlayer.isPlaying && !videoEnded)
        {
            float barWidth = 400f;
            float barHeight = 8f;
            Rect barBgRect = new Rect(
                (Screen.width - barWidth) * 0.5f,
                rect.yMax + 10f,
                barWidth,
                barHeight
            );

            // Save current GUI color
            Color oldColor = GUI.color;

            // Draw background of progress bar
            GUI.color = new Color(1f, 1f, 1f, 0.3f);
            GUI.Box(barBgRect, GUIContent.none);

            // Draw progress fill
            float progress = (float)(videoPlayer.time / videoPlayer.length);
            GUI.color = Color.white;
            Rect barFillRect = new Rect(
                barBgRect.x,
                barBgRect.y,
                barBgRect.width * progress,
                barBgRect.height
            );
            GUI.Box(barFillRect, GUIContent.none);

            // Restore original GUI color
            GUI.color = oldColor;
        }
    }

    /// <summary>
    /// Cleans up event listeners when the GameObject is destroyed.
    /// Prevents memory leaks from persisted delegate references.
    /// </summary>
    private void OnDestroy()
    {
        // Clean up listeners to avoid memory leaks
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoEnded;
        }
    }
}