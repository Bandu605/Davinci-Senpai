// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/UI/DialogueUI.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Manages the visual representation of dialogue interactions in the Unity UI Toolkit (UIElements).
/// Handles display of dialogue text, speaker information, choices, and typing effects with audio feedback.
/// Coordinates with the DialogueManager to present narrative content to the player.
/// </summary>
public class DialogueUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private UIDocument dialogueDocument;
    [SerializeField] private StyleSheet dialogueStyleSheet;

    [Header("Typing Sound - DRAG AUDIO CLIP HERE")]
    public AudioClip typingSound;

    [Header("Typing Effect")]
    [SerializeField] private bool useTypingEffect = true;
    [SerializeField] private float typingSpeed = 0.05f;
    [SerializeField] private float typingVolume = 0.3f;

    [Header("Debug Settings")]
    [SerializeField] private bool enableDebug = true;

    // UI Components
    private VisualElement root;
    private VisualElement dialoguePanel;
    private VisualElement speakerPanel;
    private VisualElement speakerPortrait;
    private Label speakerNameLabel;
    private Label dialogueTextLabel;
    private VisualElement choicesContainer;
    private Button continueButton;
    private Button skipButton;
    private Button sceneContinueButton;

    // Dialogue state
    private bool isTyping = false;
    private string fullText = "";
    private int currentCharIndex = 0;
    private float typingTimer = 0f;
    private List<Button> activeChoiceButtons = new List<Button>();
    private bool isSubscribed = false;

    // Audio Source for typing sound
    private AudioSource typingSource;

    /// <summary>
    /// Initializes audio sources and UI components when the script instance is loaded.
    /// </summary>
    void Awake()
    {
        DebugLog("🎭 DialogueUI Awake called");
        InitializeAudioSource();
        InitializeUI();
    }

    /// <summary>
    /// Sets up event subscriptions after all objects are initialized.
    /// Implements retry logic for robust DialogueManager subscription.
    /// </summary>
    void Start()
    {
        DebugLog("🚀 DialogueUI Start called");
        StartCoroutine(RetrySubscription());
    }

    /// <summary>
    /// Called when the object becomes enabled and active.
    /// Attempts to subscribe to dialogue events if not already subscribed.
    /// </summary>
    void OnEnable()
    {
        if (!isSubscribed)
        {
            TrySubscribe();
        }
    }

    /// <summary>
    /// Called when the object becomes disabled.
    /// Unsubscribes from all dialogue events to prevent memory leaks.
    /// </summary>
    void OnDisable()
    {
        UnsubscribeFromDialogueEvents();
    }

    /// <summary>
    /// Updates the typing effect animation each frame when active.
    /// </summary>
    void Update()
    {
        if (isTyping)
        {
            UpdateTypingEffect();
        }
    }

    #region INITIALIZATION
    /// <summary>
    /// Creates and configures the AudioSource component for typing sound effects.
    /// </summary>
    private void InitializeAudioSource()
    {
        // Create AudioSource specifically for typing sounds
        GameObject typingObject = new GameObject("DialogueTypingSource");
        typingObject.transform.SetParent(transform);
        typingSource = typingObject.AddComponent<AudioSource>();
        typingSource.playOnAwake = false;
        typingSource.loop = false;
        typingSource.volume = typingVolume;

        DebugLog("✅ Typing Audio Source initialized");
    }

    /// <summary>
    /// Initializes all UI components, applying styles and finding or creating necessary elements.
    /// </summary>
    private void InitializeUI()
    {
        if (dialogueDocument == null)
        {
            dialogueDocument = GetComponent<UIDocument>();
            if (dialogueDocument == null)
            {
                Debug.LogError("❌ UIDocument not found!");
                return;
            }
        }

        root = dialogueDocument.rootVisualElement;
        if (root == null)
        {
            Debug.LogError("❌ Root VisualElement is null! Check that UIDocument is properly configured.");
            return;
        }

        ApplyStyleSheet();
        FindUIElements();

        if (dialoguePanel == null)
        {
            DebugLog("⚠️ dialogue-panel not found in UXML, creating dynamically");
            CreateDialogueUI();
        }

        HideDialogue();
        DebugLog("✅ UI initialized successfully");
    }

    /// <summary>
    /// Applies the specified StyleSheet to the UI document if available.
    /// </summary>
    private void ApplyStyleSheet()
    {
        if (dialogueStyleSheet != null && !root.styleSheets.Contains(dialogueStyleSheet))
        {
            root.styleSheets.Add(dialogueStyleSheet);
            DebugLog($"✅ StyleSheet applied: {dialogueStyleSheet.name}");
        }
        else if (dialogueStyleSheet == null)
        {
            Debug.LogWarning("⚠️ No StyleSheet assigned!");
        }
    }

    /// <summary>
    /// Locates and caches references to all UI elements defined in the UXML template.
    /// </summary>
    private void FindUIElements()
    {
        dialoguePanel = root.Q<VisualElement>("dialogue-panel");
        speakerPanel = root.Q<VisualElement>("speaker-panel");
        speakerPortrait = root.Q<VisualElement>("speaker-portrait");
        speakerNameLabel = root.Q<Label>("speaker-name");
        dialogueTextLabel = root.Q<Label>("dialogue-text");
        choicesContainer = root.Q<VisualElement>("choices-container");
        continueButton = root.Q<Button>("continue-button");
        skipButton = root.Q<Button>("skip-button");
        sceneContinueButton = root.Q<Button>("scene-continue-button");

        if (continueButton != null) continueButton.clicked += OnContinueClicked;
        if (skipButton != null) skipButton.clicked += OnSkipClicked;
        if (sceneContinueButton != null) sceneContinueButton.clicked += OnSceneContinueClicked;
    }

    /// <summary>
    /// Dynamically creates the complete dialogue UI structure when no UXML template is provided.
    /// Builds all necessary VisualElements with appropriate classes and styling.
    /// </summary>
    private void CreateDialogueUI()
    {
        dialoguePanel = new VisualElement();
        dialoguePanel.name = "dialogue-panel";
        dialoguePanel.AddToClassList("dialogue-panel");

        speakerPanel = new VisualElement();
        speakerPanel.name = "speaker-panel";
        speakerPanel.AddToClassList("speaker-panel");

        speakerPortrait = new VisualElement();
        speakerPortrait.name = "speaker-portrait";
        speakerPortrait.AddToClassList("speaker-portrait");

        speakerNameLabel = new Label("Speaker");
        speakerNameLabel.name = "speaker-name";
        speakerNameLabel.AddToClassList("speaker-name");

        dialogueTextLabel = new Label("Dialogue text...");
        dialogueTextLabel.name = "dialogue-text";
        dialogueTextLabel.AddToClassList("dialogue-text");

        choicesContainer = new VisualElement();
        choicesContainer.name = "choices-container";
        choicesContainer.AddToClassList("choices-container");

        VisualElement buttonContainer = new VisualElement();
        buttonContainer.AddToClassList("button-container");

        continueButton = new Button { text = "Continue ▶" };
        continueButton.name = "continue-button";
        continueButton.AddToClassList("continue-button");
        continueButton.clicked += OnContinueClicked;

        skipButton = new Button { text = "Skip" };
        skipButton.name = "skip-button";
        skipButton.AddToClassList("skip-button");
        skipButton.clicked += OnSkipClicked;

        sceneContinueButton = new Button { text = "Proceed to the next area ▶" };
        sceneContinueButton.name = "scene-continue-button";
        sceneContinueButton.AddToClassList("scene-continue-button");
        sceneContinueButton.clicked += OnSceneContinueClicked;

        speakerPanel.Add(speakerPortrait);
        speakerPanel.Add(speakerNameLabel);

        buttonContainer.Add(continueButton);
        buttonContainer.Add(sceneContinueButton);
        buttonContainer.Add(skipButton);

        dialoguePanel.Add(speakerPanel);
        dialoguePanel.Add(dialogueTextLabel);
        dialoguePanel.Add(choicesContainer);
        dialoguePanel.Add(buttonContainer);

        root.Add(dialoguePanel);
    }
    #endregion

    #region DIALOGUE EVENT MANAGEMENT
    /// <summary>
    /// Attempts to subscribe to DialogueManager events with retry logic for robustness.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator RetrySubscription()
    {
        int attempts = 0;
        int maxAttempts = 10;

        while (!isSubscribed && attempts < maxAttempts)
        {
            yield return new WaitForSeconds(0.1f);
            if (DialogueManager.Instance != null)
            {
                TrySubscribe();
                if (isSubscribed)
                {
                    DebugLog($"✅ DialogueUI subscribed after {attempts + 1} attempts");
                    yield break;
                }
            }
            attempts++;
        }

        if (!isSubscribed)
        {
            Debug.LogError("❌ CRITICAL: DialogueUI failed to subscribe after multiple attempts!");
        }
    }

    /// <summary>
    /// Attempts to subscribe to DialogueManager events if not already subscribed.
    /// </summary>
    private void TrySubscribe()
    {
        if (isSubscribed) return;

        if (DialogueManager.Instance != null)
        {
            SubscribeToDialogueEvents();
        }
        else
        {
            Debug.LogWarning("⚠️ DialogueManager.Instance is null, will retry...");
        }
    }

    /// <summary>
    /// Subscribes to all DialogueManager events for handling dialogue flow.
    /// </summary>
    private void SubscribeToDialogueEvents()
    {
        if (isSubscribed) return;

        if (DialogueManager.Instance == null)
        {
            Debug.LogError("❌ Cannot subscribe: DialogueManager.Instance is null");
            return;
        }

        UnsubscribeFromDialogueEvents();

        DialogueManager.Instance.OnDialogueStarted += OnDialogueStarted;
        DialogueManager.Instance.OnNodeChanged += OnNodeChanged;
        DialogueManager.Instance.OnDialogueEnded += OnDialogueEnded;

        isSubscribed = true;
        DebugLog("✅ Subscribed to DialogueManager events");
    }

    /// <summary>
    /// Unsubscribes from all DialogueManager events to prevent memory leaks.
    /// </summary>
    private void UnsubscribeFromDialogueEvents()
    {
        if (!isSubscribed) return;

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueStarted -= OnDialogueStarted;
            DialogueManager.Instance.OnNodeChanged -= OnNodeChanged;
            DialogueManager.Instance.OnDialogueEnded -= OnDialogueEnded;
        }

        isSubscribed = false;
        DebugLog("✅ Unsubscribed from DialogueManager events");
    }

    /// <summary>
    /// Handles the start of a dialogue session.
    /// </summary>
    /// <param name="tree">The DialogueTree that has started.</param>
    private void OnDialogueStarted(DialogueTree tree)
    {
        DebugLog($"🎬 Dialogue started: {tree?.treeName}");
        ShowDialogue();
    }

    /// <summary>
    /// Handles changes to the current dialogue node.
    /// </summary>
    /// <param name="node">The new DialogueNode to display.</param>
    private void OnNodeChanged(DialogueNode node)
    {
        DebugLog($"💬 Node changed: {node?.nodeID}");
        DisplayNode(node);
    }

    /// <summary>
    /// Handles the end of a dialogue session.
    /// </summary>
    /// <param name="tree">The DialogueTree that has ended.</param>
    private void OnDialogueEnded(DialogueTree tree)
    {
        DebugLog($"🏁 Dialogue ended: {tree?.treeName}");
        StopTypingSound();
        HideDialogue();
    }
    #endregion

    #region UI MANAGEMENT
    /// <summary>
    /// Displays the content of a dialogue node in the UI.
    /// </summary>
    /// <param name="node">The DialogueNode to display.</param>
    private void DisplayNode(DialogueNode node)
    {
        if (node == null) return;

        // Update UI elements
        if (speakerNameLabel != null) speakerNameLabel.text = node.speakerName ?? "Unknown";

        if (speakerPortrait != null)
        {
            if (node.speakerPortrait != null)
            {
                speakerPortrait.style.backgroundImage = new StyleBackground(node.speakerPortrait);
            }
            else
            {
                var npcDialogue = FindObjectOfType<NPCDialogue>();
                if (npcDialogue != null && npcDialogue.NPCPortrait != null)
                {
                    speakerPortrait.style.backgroundImage = new StyleBackground(npcDialogue.NPCPortrait);
                }
                else
                {
                    speakerPortrait.style.backgroundImage = null;
                }
            }
        }

        // Handle text with typing effect
        if (useTypingEffect)
        {
            StartTypingEffect(node.dialogueText ?? "No text");
        }
        else
        {
            if (dialogueTextLabel != null) dialogueTextLabel.text = node.dialogueText ?? "No text";
        }

        UpdateUIState(node);
    }

    /// <summary>
    /// Updates the UI state based on the current node's properties.
    /// Manages visibility of choices, continue buttons, and scene transition buttons.
    /// </summary>
    /// <param name="node">The current DialogueNode.</param>
    private void UpdateUIState(DialogueNode node)
    {
        ClearChoices();

        var availableChoices = node.GetAvailableChoices();
        bool isWaitingForScene = DialogueManager.Instance != null && DialogueManager.Instance.IsWaitingForSceneConfirmation;
        bool isEndNode = node.isEndNode;

        if (isWaitingForScene)
        {
            if (choicesContainer != null) choicesContainer.style.display = DisplayStyle.None;
            if (continueButton != null) continueButton.style.display = DisplayStyle.None;
            if (skipButton != null) skipButton.style.display = DisplayStyle.None;
            if (sceneContinueButton != null)
            {
                sceneContinueButton.style.display = DisplayStyle.Flex;
                sceneContinueButton.text = $"Proceed to {DialogueManager.Instance.GetPendingSceneName()} ▶";
            }
        }
        else if (availableChoices.Count > 0)
        {
            if (choicesContainer != null)
            {
                choicesContainer.style.display = DisplayStyle.Flex;
                foreach (var choice in availableChoices)
                {
                    CreateChoiceButton(choice);
                }
            }
            if (continueButton != null) continueButton.style.display = DisplayStyle.None;
            if (skipButton != null) skipButton.style.display = DisplayStyle.None;
            if (sceneContinueButton != null) sceneContinueButton.style.display = DisplayStyle.None;
        }
        else if (isEndNode)
        {
            if (choicesContainer != null) choicesContainer.style.display = DisplayStyle.None;
            if (sceneContinueButton != null) sceneContinueButton.style.display = DisplayStyle.None;
            if (continueButton != null)
            {
                continueButton.style.display = DisplayStyle.Flex;
                continueButton.text = "Continue ▶";
            }
            if (skipButton != null)
            {
                skipButton.style.display = DisplayStyle.None;
            }
        }
        else
        {
            if (choicesContainer != null) choicesContainer.style.display = DisplayStyle.None;
            if (sceneContinueButton != null) sceneContinueButton.style.display = DisplayStyle.None;
            if (continueButton != null)
            {
                continueButton.style.display = DisplayStyle.Flex;
                continueButton.text = "Continue ▶";
            }
            if (skipButton != null)
            {
                skipButton.style.display = DisplayStyle.Flex;
            }
        }
    }

    /// <summary>
    /// Creates a button for a dialogue choice with appropriate styling.
    /// </summary>
    /// <param name="choice">The DialogueChoice to represent as a button.</param>
    private void CreateChoiceButton(DialogueChoice choice)
    {
        if (choicesContainer == null) return;

        Button choiceButton = new Button();
        choiceButton.text = choice.choiceText ?? "No text";
        choiceButton.AddToClassList("choice-button");

        switch (choice.choiceColor)
        {
            case ChoiceColor.Positive: choiceButton.AddToClassList("choice-positive"); break;
            case ChoiceColor.Negative: choiceButton.AddToClassList("choice-negative"); break;
            case ChoiceColor.Special: choiceButton.AddToClassList("choice-special"); break;
            case ChoiceColor.Quest: choiceButton.AddToClassList("choice-quest"); break;
        }

        if (!string.IsNullOrEmpty(choice.tooltipText))
        {
            choiceButton.tooltip = choice.tooltipText;
        }

        choiceButton.clicked += () => OnChoiceSelected(choice);
        choicesContainer.Add(choiceButton);
        activeChoiceButtons.Add(choiceButton);
    }

    /// <summary>
    /// Removes all choice buttons from the UI and clears the active button list.
    /// </summary>
    private void ClearChoices()
    {
        foreach (var button in activeChoiceButtons)
        {
            if (choicesContainer != null && choicesContainer.Contains(button))
            {
                choicesContainer.Remove(button);
            }
        }
        activeChoiceButtons.Clear();
    }

    /// <summary>
    /// Handles player selection of a dialogue choice.
    /// </summary>
    /// <param name="choice">The selected DialogueChoice.</param>
    private void OnChoiceSelected(DialogueChoice choice)
    {
        DebugLog($"🎯 Choice selected: {choice.choiceText}");
        DialogueManager.Instance?.SelectChoice(choice);
    }

    /// <summary>
    /// Handles the continue button click event.
    /// </summary>
    private void OnContinueClicked()
    {
        if (isTyping)
        {
            CompleteTypingEffect();
        }
        else
        {
            DebugLog("▶️ Continue clicked");
            DialogueManager.Instance?.ContinueDialogue();
        }
    }

    /// <summary>
    /// Handles the skip button click event.
    /// </summary>
    private void OnSkipClicked()
    {
        DebugLog("⏩ Skip clicked");
        if (isTyping)
        {
            CompleteTypingEffect();
        }
        else
        {
            DialogueManager.Instance?.EndDialogue();
        }
    }

    /// <summary>
    /// Handles the scene continue button click event.
    /// </summary>
    private void OnSceneContinueClicked()
    {
        DebugLog("🎯 Scene Continue clicked");
        DialogueManager.Instance?.ConfirmSceneChange();
    }

    /// <summary>
    /// Starts the typing effect animation for dialogue text.
    /// </summary>
    /// <param name="text">The full text to type out.</param>
    private void StartTypingEffect(string text)
    {
        fullText = text;
        currentCharIndex = 0;
        isTyping = true;
        typingTimer = 0f;
        if (dialogueTextLabel != null) dialogueTextLabel.text = "";
    }

    /// <summary>
    /// Updates the typing effect animation each frame.
    /// </summary>
    private void UpdateTypingEffect()
    {
        typingTimer += Time.deltaTime;
        if (typingTimer >= typingSpeed)
        {
            typingTimer = 0f;
            if (currentCharIndex < fullText.Length)
            {
                currentCharIndex++;
                if (dialogueTextLabel != null)
                {
                    dialogueTextLabel.text = fullText.Substring(0, currentCharIndex);
                }

                // Play typing sound every 3 characters
                if (currentCharIndex % 3 == 0)
                {
                    PlayTypingSound();
                }
            }
            else
            {
                CompleteTypingEffect();
            }
        }
    }

    /// <summary>
    /// Completes the typing effect immediately, showing all text.
    /// </summary>
    private void CompleteTypingEffect()
    {
        isTyping = false;
        currentCharIndex = fullText.Length;
        if (dialogueTextLabel != null) dialogueTextLabel.text = fullText;
        StopTypingSound();
    }

    /// <summary>
    /// Shows the dialogue UI panel.
    /// </summary>
    private void ShowDialogue()
    {
        if (dialoguePanel != null) dialoguePanel.style.display = DisplayStyle.Flex;
    }

    /// <summary>
    /// Hides the dialogue UI panel and cleans up state.
    /// </summary>
    private void HideDialogue()
    {
        if (dialoguePanel != null)
        {
            dialoguePanel.style.display = DisplayStyle.None;
            ClearChoices();
            isTyping = false;
            StopTypingSound();
        }
    }
    #endregion

    #region TYPING SOUND MANAGEMENT
    /// <summary>
    /// Plays the typing sound effect.
    /// </summary>
    private void PlayTypingSound()
    {
        if (typingSound != null && typingSource != null)
        {
            typingSource.PlayOneShot(typingSound);
            DebugLog("⌨️ Playing typing sound");
        }
    }

    /// <summary>
    /// Stops the typing sound effect.
    /// </summary>
    private void StopTypingSound()
    {
        if (typingSource != null)
        {
            typingSource.Stop();
        }
    }
    #endregion

    #region DEBUG AND UTILITY
    /// <summary>
    /// Logs debug messages to the Unity console if debug mode is enabled.
    /// </summary>
    /// <param name="message">The debug message to log.</param>
    private void DebugLog(string message)
    {
        if (enableDebug)
        {
            Debug.Log($"[DialogueUI] {message}");
        }
    }

    /// <summary>
    /// Tests the typing sound effect.
    /// </summary>
    [ContextMenu("🔊 Test Typing Sound")]
    public void TestTypingSound()
    {
        if (typingSound != null)
        {
            PlayTypingSound();
            Debug.Log("✅ Testing typing sound");
        }
        else
        {
            Debug.LogWarning("⚠️ Typing sound not assigned!");
        }
    }

    /// <summary>
    /// Displays current typing effect settings in the Unity console.
    /// </summary>
    [ContextMenu("⚙️ Show Typing Settings")]
    public void ShowTypingSettings()
    {
        Debug.Log("=== ⌨️ TYPING SETTINGS ===");
        Debug.Log($"Use Typing Effect: {useTypingEffect}");
        Debug.Log($"Typing Speed: {typingSpeed}");
        Debug.Log($"Typing Volume: {typingVolume}");
        Debug.Log($"Typing Sound: {typingSound?.name ?? "NULL"}");
    }
    #endregion

    /// <summary>
    /// Cleans up event subscriptions and audio resources when the GameObject is destroyed.
    /// </summary>
    void OnDestroy()
    {
        UnsubscribeFromDialogueEvents();

        if (continueButton != null) continueButton.clicked -= OnContinueClicked;
        if (skipButton != null) skipButton.clicked -= OnSkipClicked;
        if (sceneContinueButton != null) sceneContinueButton.clicked -= OnSceneContinueClicked;

        StopTypingSound();
    }
}