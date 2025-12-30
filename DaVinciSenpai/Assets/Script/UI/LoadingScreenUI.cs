// -----------------------------------------------------------------------------------------
// File: Script/UI/LoadingScreenUI.cs
// Version: 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Manages a loading screen implemented with UI Toolkit.
/// Handles scene loading, fake minimum load time, progress bar updates,
/// rotating tips, and background image configuration.
/// </summary>
public class LoadingScreenUI : MonoBehaviour
{
    // Singleton instance accessible from other systems (e.g. menu controllers)
    public static LoadingScreenUI Instance { get; private set; }

    [Header("Config")]
    // Optional background image displayed behind the loading UI
    [SerializeField] private Sprite backgroundSprite;

    // Minimum amount of time (in seconds) the loading screen stays visible,
    // even if the scene loads faster
    [SerializeField] private float fakeMinimumLoadTime = 2f;

    // List of gameplay tips shown during loading
    [SerializeField] private string[] tips;

    // Time interval (seconds) between tip changes
    [SerializeField] private float tipChangeInterval = 4f;

    [Header("UI Toolkit")]
    // UIDocument containing the loading screen UI (UXML)
    [SerializeField] private UIDocument uiDocument;

    // Root visual element of the UI Toolkit hierarchy
    private VisualElement root;

    // Background container element (used to display background sprite)
    private VisualElement backgroundElement;

    // UI labels
    private Label titleLabel;
    private Label subtitleLabel;
    private Label tipLabel;

    // Progress bar showing loading progress
    private ProgressBar progressBar;

    // Coroutine handling scene loading
    private Coroutine loadRoutine;

    // Coroutine handling rotating tips
    private Coroutine tipsRoutine;

    private void Awake()
    {
        // Singleton enforcement: destroy duplicate instances
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[LoadingScreenUI] Duplicate instance, destroying this one.");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Auto-assign UIDocument if not set in Inspector
        if (uiDocument == null)
            uiDocument = GetComponent<UIDocument>();

        // If no UIDocument is found, abort initialization
        if (uiDocument == null)
        {
            Debug.LogError("[LoadingScreenUI] Missing UIDocument!");
            return;
        }

        // Cache root visual element
        root = uiDocument.rootVisualElement;

        // Query UI elements by name (must match UXML element names)
        backgroundElement = root.Q<VisualElement>("LoadingBackground");
        titleLabel = root.Q<Label>("LoadingTitle");
        subtitleLabel = root.Q<Label>("LoadingSubtitle");
        tipLabel = root.Q<Label>("LoadingTip");
        progressBar = root.Q<ProgressBar>("LoadingProgress");

        // Hide loading screen by default
        root.style.display = DisplayStyle.None;

        // Apply background image if provided
        if (backgroundSprite != null && backgroundElement != null)
        {
            backgroundElement.style.backgroundImage = new StyleBackground(backgroundSprite);
        }
    }

    /// <summary>
    /// Called externally (e.g. from a menu) to load a scene
    /// while displaying the loading screen.
    /// </summary>
    public void LoadSceneWithLoading(string sceneName)
    {
        // Prevent starting multiple loading routines at once
        if (loadRoutine != null)
        {
            Debug.LogWarning("[LoadingScreenUI] Load already in progress.");
            return;
        }

        loadRoutine = StartCoroutine(LoadSceneRoutine(sceneName));
    }

    /// <summary>
    /// Coroutine that performs asynchronous scene loading
    /// while updating progress bar and tips.
    /// </summary>
    private IEnumerator LoadSceneRoutine(string sceneName)
    {
        Debug.Log($"[LoadingScreenUI] START loading scene: {sceneName}");
        Show();

        // Reset progress bar
        if (progressBar != null)
            progressBar.value = 0f;

        // Start rotating tips
        if (tipsRoutine != null)
            StopCoroutine(tipsRoutine);
        tipsRoutine = StartCoroutine(RotateTips());

        // Begin asynchronous scene loading
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        float elapsed = 0f;

        // Update progress until scene is ready to activate
        while (!op.isDone)
        {
            elapsed += Time.unscaledDeltaTime;

            // Normalize Unity's async progress (0..0.9 -> 0..1)
            float loadProgress = Mathf.Clamp01(op.progress / 0.9f);

            // Normalize fake time progress
            float t = Mathf.Clamp01(elapsed / fakeMinimumLoadTime);

            // Smoothly interpolate progress bar value
            if (progressBar != null)
                progressBar.value = Mathf.Lerp(0f, loadProgress, t);

            // Unity reaches 0.9 and waits for scene activation
            if (op.progress >= 0.9f && elapsed >= fakeMinimumLoadTime)
                break;

            yield return null;
        }

        // Ensure progress bar reaches 100%
        if (progressBar != null)
            progressBar.value = 1f;

        // Small delay so the player can see full bar
        yield return new WaitForSecondsRealtime(0.25f);

        // Allow scene activation
        op.allowSceneActivation = true;

        // Stop rotating tips
        if (tipsRoutine != null)
        {
            StopCoroutine(tipsRoutine);
            tipsRoutine = null;
        }

        Debug.Log("[LoadingScreenUI] Scene ready, closing loading screen");
        Hide();
        loadRoutine = null;
    }

    /// <summary>
    /// Coroutine that cycles through tips at a fixed interval.
    /// </summary>
    private IEnumerator RotateTips()
    {
        if (tipLabel == null || tips == null || tips.Length == 0)
            yield break;

        int index = 0;

        while (true)
        {
            tipLabel.text = tips[index];
            index = (index + 1) % tips.Length;
            yield return new WaitForSecondsRealtime(tipChangeInterval);
        }
    }

    /// <summary>
    /// Shows the loading screen UI.
    /// </summary>
    public void Show()
    {
        if (root == null) return;
        root.style.display = DisplayStyle.Flex;
    }

    /// <summary>
    /// Hides the loading screen UI.
    /// </summary>
    public void Hide()
    {
        if (root == null) return;
        root.style.display = DisplayStyle.None;
    }

    /// <summary>
    /// Sets or changes the background image at runtime or from Inspector.
    /// </summary>
    public void SetBackground(Sprite sprite)
    {
        backgroundSprite = sprite;

        if (backgroundElement != null && sprite != null)
        {
            backgroundElement.style.backgroundImage = new StyleBackground(sprite);
        }
    }
}
