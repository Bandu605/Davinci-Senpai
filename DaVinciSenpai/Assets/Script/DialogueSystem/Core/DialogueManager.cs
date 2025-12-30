// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Core/DialogueManager.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Singleton manager for the entire dialogue system.
/// Handles dialogue flow, state, input locking, and event triggering.
/// Provides centralized control for all dialogue-related operations including scene transitions,
/// system locking, and custom event handling.
/// </summary>
/// <remarks>
/// This manager coordinates between dialogue UI, game systems, and external event listeners.
/// Implements proper singleton pattern with DontDestroyOnLoad for persistent dialogue state.
/// </remarks>
public class DialogueManager : MonoBehaviour
{
    /// <summary>
    /// Singleton instance of DialogueManager accessible globally.
    /// Ensures only one dialogue manager exists across scene transitions.
    /// </summary>
    public static DialogueManager Instance { get; private set; }

    [Header("Configuration")]
    [Tooltip("Enable debug logging for dialogue system operations and state changes")]
    [SerializeField] private bool debugMode = true;

    [Header("Scene Transition Settings")]
    [Tooltip("Scene name pending confirmation for transition")]
    private string pendingSceneChange = "";

    [Tooltip("Whether system is waiting for player confirmation before scene change")]
    private bool waitingForSceneConfirmation = false;

    // ===========================================
    // DELEGATES (EVENTS)
    // ===========================================

    /// <summary>
    /// Event triggered when a new dialogue sequence begins.
    /// Parameter: DialogueTree - The dialogue tree that started.
    /// </summary>
    public System.Action<DialogueTree> OnDialogueStarted;

    /// <summary>
    /// Event triggered when dialogue progresses to a new node.
    /// Parameter: DialogueNode - The new current dialogue node.
    /// </summary>
    public System.Action<DialogueNode> OnNodeChanged;

    /// <summary>
    /// Event triggered when a dialogue sequence ends.
    /// Parameter: DialogueTree - The dialogue tree that ended.
    /// </summary>
    public System.Action<DialogueTree> OnDialogueEnded;

    /// <summary>
    /// Event used to notify external systems (like QuestManager) of custom dialogue events.
    /// Parameters: (eventKey, eventValue)
    /// </summary>
    public System.Action<string, string> OnCustomEventTriggered;

    /// <summary>
    /// Gets whether a dialogue sequence is currently active.
    /// </summary>
    public bool IsDialogueActive { get; private set; }

    /// <summary>
    /// Gets the currently active dialogue tree.
    /// </summary>
    public DialogueTree CurrentTree { get; private set; }

    /// <summary>
    /// Gets the current dialogue node being displayed.
    /// </summary>
    public DialogueNode CurrentNode { get; private set; }

    /// <summary>
    /// Gets whether the system is waiting for scene change confirmation.
    /// </summary>
    public bool IsWaitingForSceneConfirmation
    {
        get { return waitingForSceneConfirmation; }
    }

    private Dictionary<string, bool> dialogueFlags = new Dictionary<string, bool>();
    private NPCDialogue currentNPC;

    /// <summary>
    /// Initializes the singleton instance and ensures persistence across scenes.
    /// Destroys duplicate instances to maintain singleton pattern.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("✅ DialogueManager Awake");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Starts a new dialogue sequence with a given DialogueTree.
    /// </summary>
    /// <param name="tree">The DialogueTree asset to start.</param>
    /// <param name="npc">Optional NPCDialogue component reference for context.</param>
    /// <remarks>
    /// Locks player input and movement systems, initializes the dialogue tree,
    /// and triggers OnDialogueStarted event for UI systems to respond.
    /// </remarks>
    public void StartDialogue(DialogueTree tree, NPCDialogue npc = null)
    {
        if (IsDialogueActive || tree == null) return;

        Debug.Log("🔧 Starting dialogue: " + tree.treeName);
        tree.Initialize(true);
        var startNode = tree.GetStartNode();

        if (startNode == null)
        {
            Debug.LogError("❌ Failed to get start node");
            return;
        }

        currentNPC = npc;
        LockSystemsForDialogue(true);
        CurrentTree = tree;
        CurrentNode = startNode;
        IsDialogueActive = true;

        if (OnDialogueStarted != null)
            OnDialogueStarted.Invoke(tree);

        if (OnNodeChanged != null)
            OnNodeChanged.Invoke(CurrentNode);

        if (debugMode) Debug.Log("🚀 Dialogue started: " + tree.treeName);
    }

    /// <summary>
    /// Advances the dialogue to the next node or ends it.
    /// </summary>
    /// <remarks>
    /// Executes current node events, handles scene change confirmations,
    /// and manages dialogue progression based on node configuration.
    /// </remarks>
    public void ContinueDialogue()
    {
        if (waitingForSceneConfirmation)
        {
            Debug.Log("⏳ Waiting for scene change confirmation - ignoring continue");
            return;
        }

        if (!IsDialogueActive || CurrentNode == null) return;

        Debug.Log("▶️ Continuing dialogue from node: " + CurrentNode.nodeID);

        bool isTrueEndNode = CurrentNode.isEndNode;

        // 2. Execute current node events
        if (CurrentNode.events != null && CurrentNode.events.Count > 0)
        {
            Debug.Log($"🎯 Executing {CurrentNode.events.Count} events from node: {CurrentNode.nodeID}");

            foreach (var dialogueEvent in CurrentNode.events)
            {
                if (debugMode) Debug.Log($"   🎯 Executing event: {dialogueEvent.eventType}");
                dialogueEvent.Execute();
            }
        }

        if (waitingForSceneConfirmation)
        {
            Debug.Log("🛑 Dialogue paused - waiting for scene change confirmation");
            return;
        }

        if (isTrueEndNode)
        {
            Debug.Log($"🏁 Reached end node: {CurrentNode.nodeID}");
            EndDialogue();
            return;
        }

        if (!string.IsNullOrEmpty(CurrentNode.nextNodeID))
        {
            CurrentTree.Initialize(true);
            var nextNode = CurrentTree.GetNode(CurrentNode.nextNodeID);
            if (nextNode != null)
            {
                CurrentNode = nextNode;
                if (OnNodeChanged != null)
                    OnNodeChanged.Invoke(CurrentNode);

                if (debugMode) Debug.Log("➡️ Continued to node: " + CurrentNode.nodeID);
            }
            else
            {
                Debug.LogError("❌ Failed to find next node: " + CurrentNode.nextNodeID);
                EndDialogue();
            }
        }
        else
        {
            Debug.Log("🏁 No next node specified and not explicit end node - ending dialogue");
            EndDialogue();
        }
    }

    /// <summary>
    /// Handles the selection of a choice, moving the dialogue to the target node.
    /// </summary>
    /// <param name="choice">The selected dialogue choice.</param>
    /// <remarks>
    /// Executes choice-specific events before transitioning to the target node.
    /// </remarks>
    public void SelectChoice(DialogueChoice choice)
    {
        if (!IsDialogueActive) return;

        Debug.Log("🎯 Selecting choice: " + choice.choiceText);

        foreach (var choiceEvent in choice.events)
        {
            choiceEvent.Execute();
        }

        if (!string.IsNullOrEmpty(choice.targetNodeID))
        {
            CurrentTree.Initialize(true);
            var nextNode = CurrentTree.GetNode(choice.targetNodeID);
            if (nextNode != null)
            {
                CurrentNode = nextNode;
                if (OnNodeChanged != null)
                    OnNodeChanged.Invoke(CurrentNode);

                if (debugMode) Debug.Log("➡️ Moved to node: " + CurrentNode.nodeID);
            }
            else
            {
                Debug.LogError("❌ Failed to find target node: " + choice.targetNodeID);
                EndDialogue();
            }
        }
        else
        {
            Debug.Log("🏁 Choice leads to dialogue end");
            EndDialogue();
        }
    }

    /// <summary>
    /// Immediately ends the current dialogue sequence.
    /// </summary>
    /// <remarks>
    /// Unlocks all systems, clears dialogue state, and triggers OnDialogueEnded event.
    /// Also clears any pending scene change requests.
    /// </remarks>
    public void EndDialogue()
    {
        if (!IsDialogueActive) return;

        Debug.Log("🏁 Ending dialogue");
        LockSystemsForDialogue(false);

        pendingSceneChange = "";
        waitingForSceneConfirmation = false;

        var endedTree = CurrentTree;
        CurrentTree = null;
        CurrentNode = null;
        currentNPC = null;
        IsDialogueActive = false;

        if (OnDialogueEnded != null)
            OnDialogueEnded.Invoke(endedTree);

        if (debugMode) Debug.Log("🏁 Dialogue ended: " + (endedTree != null ? endedTree.treeName : "null"));
    }

    // ===========================================
    // SCENE TRANSITION LOGIC
    // ===========================================

    /// <summary>
    /// Prepares for a scene change and waits for player confirmation.
    /// </summary>
    /// <param name="sceneName">Name of the scene to transition to.</param>
    /// <remarks>
    /// Sets up pending scene change and enters confirmation waiting state.
    /// Triggers UI updates through OnNodeChanged event.
    /// </remarks>
    public void PrepareSceneChange(string sceneName)
    {
        pendingSceneChange = sceneName;
        waitingForSceneConfirmation = true;

        Debug.Log($"⏳ Scene change prepared: {sceneName} - Waiting for player confirmation");

        if (OnNodeChanged != null)
            OnNodeChanged.Invoke(CurrentNode);
    }

    /// <summary>
    /// Confirms and executes pending scene change.
    /// </summary>
    /// <remarks>
    /// Ends current dialogue and loads scene through LoadingScreenUI if available.
    /// Falls back to direct SceneManager loading if no loading system present.
    /// </remarks>
    public void ConfirmSceneChange()
    {
        if (!string.IsNullOrEmpty(pendingSceneChange) && waitingForSceneConfirmation)
        {
            string sceneToLoad = pendingSceneChange;
            pendingSceneChange = "";
            waitingForSceneConfirmation = false;

            Debug.Log($"🎬 Loading scene with loading screen: {sceneToLoad}");

            // Close dialogue BEFORE showing loading screen
            EndDialogue();

            // Use loading screen instead of direct loading
            if (LoadingScreenUI.Instance != null)
            {
                LoadingScreenUI.Instance.LoadSceneWithLoading(sceneToLoad);
            }
            else
            {
                Debug.LogWarning("⚠️ LoadingScreenUI.Instance not found - falling back to direct load");
                SceneManager.LoadScene(sceneToLoad);
            }
        }
    }

    /// <summary>
    /// Gets the name of the pending scene for transition.
    /// </summary>
    /// <returns>Scene name if pending change exists; otherwise empty string.</returns>
    public string GetPendingSceneName()
    {
        return pendingSceneChange;
    }

    // ===========================================
    // INPUT AND MOVEMENT LOCKING
    // ===========================================

    /// <summary>
    /// Locks or unlocks game systems for dialogue mode.
    /// </summary>
    /// <param name="lockForDialogue">True to lock systems, false to unlock.</param>
    /// <remarks>
    /// Manages cursor visibility, input system, movement system, and camera system locking.
    /// Performs comprehensive verification of lock states after application.
    /// </remarks>
    private void LockSystemsForDialogue(bool lockForDialogue)
    {
        if (debugMode) Debug.Log($"🔒 LockSystemsForDialogue: {lockForDialogue}");

        // CURSOR MANAGEMENT
        if (lockForDialogue)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // LOCK INPUT SYSTEM - FORCED
        if (InputSystem.Instance != null)
        {
            InputSystem.Instance.LockInput(lockForDialogue);
            if (debugMode) Debug.Log("🎮 InputSystem " + (lockForDialogue ? "locked" : "unlocked"));

            // IMMEDIATE DEBUG
            Debug.Log($"🔍 InputSystem lock status: {InputSystem.Instance.IsInputLocked}");
        }
        else
        {
            Debug.LogError("❌ InputSystem.Instance è null!");
        }

        // LOCK MOVEMENT SYSTEM - FIND MULTIPLE FOR SAFETY
        MovementSystem[] movementSystems = FindObjectsOfType<MovementSystem>();
        Debug.Log($"🔍 Trovati {movementSystems.Length} MovementSystem");

        foreach (MovementSystem movementSystem in movementSystems)
        {
            if (movementSystem != null)
            {
                Debug.Log($"🔍 Bloccando MovementSystem: {movementSystem.gameObject.name}");
                movementSystem.SetExternalMovementLock(lockForDialogue);

                // IMMEDIATE VERIFICATION
                Debug.Log($"🔍 MovementSystem lock status: {movementSystem.IsExternallyLocked}");
                Debug.Log($"🔍 MovementSystem CanMove: {movementSystem.CanMove}");

                if (debugMode) Debug.Log("🏃 MovementSystem " + (lockForDialogue ? "locked" : "unlocked"));

                // FORCE IMMEDIATE RESET
                if (lockForDialogue)
                {
                    movementSystem.ForceResetMovement();
                }
            }
        }

        if (movementSystems.Length == 0)
        {
            Debug.LogError("❌ Nessun MovementSystem trovato!");
        }

        // LOCK CAMERA SYSTEM
        CameraSystem cameraSystem = FindAnyObjectByType<CameraSystem>();
        if (cameraSystem != null)
        {
            cameraSystem.SetCameraLockForDialogue(lockForDialogue);
            if (debugMode) Debug.Log("📷 CameraSystem " + (lockForDialogue ? "locked for dialogue" : "unlocked"));
        }

        // FINAL VERIFICATION
        StartCoroutine(FinalLockVerification(lockForDialogue));
    }

    /// <summary>
    /// Coroutine for final verification of system lock states.
    /// </summary>
    /// <param name="expectedLock">Expected lock state to verify against.</param>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator FinalLockVerification(bool expectedLock)
    {
        yield return new WaitForEndOfFrame();

        Debug.Log("=== 🔍 FINAL LOCK VERIFICATION ===");
        Debug.Log($"InputSystem locked: {InputSystem.Instance.IsInputLocked} (should be: {expectedLock})");

        MovementSystem ms = FindAnyObjectByType<MovementSystem>();
        if (ms != null)
        {
            Debug.Log($"MovementSystem locked: {ms.IsExternallyLocked} (should be: {expectedLock})");
            Debug.Log($"MovementSystem CanMove: {ms.CanMove} (should be: {!expectedLock})");
            Debug.Log($"MovementSystem Velocity: {ms.Velocity}");
        }

        Debug.Log($"Cursor visible: {Cursor.visible} (should be: {expectedLock})");
        Debug.Log("=== END VERIFICATION ===");
    }

    /// <summary>
    /// Helper coroutine for delayed input system state verification.
    /// </summary>
    /// <param name="expectedLockState">Expected lock state for verification.</param>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator DelayedInputCheck(bool expectedLockState)
    {
        yield return new WaitForEndOfFrame();
        Debug.Log($"🔍 INPUT VERIFICATION: InputSystem.IsInputLocked = {InputSystem.Instance.IsInputLocked} (should be: {expectedLockState})");
    }

    // ===========================================
    // FLAGS AND CONDITIONS
    // ===========================================

    /// <summary>
    /// Sets a boolean flag in the dialogue flag dictionary.
    /// </summary>
    /// <param name="flagName">Name of the flag to set.</param>
    /// <param name="value">Boolean value to assign to the flag.</param>
    public void SetFlag(string flagName, bool value)
    {
        dialogueFlags[flagName] = value;
        if (debugMode) Debug.Log("🏴‍☠️ Flag set: " + flagName + " = " + value);
    }

    /// <summary>
    /// Retrieves the value of a dialogue flag.
    /// </summary>
    /// <param name="flagName">Name of the flag to retrieve.</param>
    /// <returns>True if flag exists and is true; otherwise false.</returns>
    public bool GetFlag(string flagName)
    {
        return dialogueFlags.ContainsKey(flagName) && dialogueFlags[flagName];
    }

    // ===========================================
    // CUSTOM EVENT TRIGGERING
    // ===========================================

    /// <summary>
    /// Triggers a custom event that can be listened to by external systems (e.g., QuestManager).
    /// </summary>
    /// <param name="eventKey">Identifier for the custom event.</param>
    /// <param name="eventValue">Value associated with the event.</param>
    public void TriggerCustomEvent(string eventKey, string eventValue)
    {
        if (debugMode) Debug.Log("🎪 Custom event: " + eventKey + " = " + eventValue);

        if (OnCustomEventTriggered != null)
            OnCustomEventTriggered.Invoke(eventKey, eventValue);
    }

    /// <summary>
    /// Evaluates a custom condition through DialogueManager callbacks.
    /// </summary>
    /// <param name="conditionKey">Identifier for the custom condition.</param>
    /// <param name="conditionValue">Value to compare against.</param>
    /// <returns>Always returns true in base implementation - override for custom logic.</returns>
    public bool EvaluateCustomCondition(string conditionKey, string conditionValue)
    {
        if (debugMode) Debug.Log("Evaluating custom condition: " + conditionKey + " = " + conditionValue);
        return true;
    }

    /// <summary>
    /// Cleans up singleton instance reference when GameObject is destroyed.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// ContextMenu method for debugging current dialogue state.
    /// </summary>
    [ContextMenu("Debug Dialogue State")]
    public void DebugDialogueState()
    {
        Debug.Log("=== 🗣️ DIALOGUE MANAGER DEBUG ===");
        Debug.Log($"IsDialogueActive: {IsDialogueActive}");
        Debug.Log($"CurrentTree: {(CurrentTree != null ? CurrentTree.treeName : "None")}");
        Debug.Log($"CurrentNode: {(CurrentNode != null ? CurrentNode.nodeID : "None")}");

        MovementSystem movementSystem = FindAnyObjectByType<MovementSystem>();
        Debug.Log($"MovementSystem trovato: {movementSystem != null}");
        if (movementSystem != null)
        {
            Debug.Log($"MovementSystem.IsExternallyLocked: {movementSystem.IsExternallyLocked}");
            Debug.Log($"MovementSystem.CanMove: {movementSystem.CanMove}");
        }

        Debug.Log($"InputSystem Locked: {(InputSystem.Instance != null ? InputSystem.Instance.IsInputLocked : false)}");
        Debug.Log($"Cursor visible: {Cursor.visible}");
        Debug.Log($"Cursor lock state: {Cursor.lockState}");
    }

    /// <summary>
    /// ContextMenu method for testing dialogue locking functionality.
    /// </summary>
    [ContextMenu("Test Dialogue Lock")]
    public void TestDialogueLock()
    {
        Debug.Log("=== 🧪 TEST DIALOGUE LOCK ===");

        // Simulate dialogue start
        LockSystemsForDialogue(true);

        // Verify state
        MovementSystem movementSystem = FindAnyObjectByType<MovementSystem>();
        if (movementSystem != null)
        {
            Debug.Log($"MovementSystem.CanMove: {movementSystem.CanMove}");
            Debug.Log($"MovementSystem.IsExternallyLocked: {movementSystem.IsExternallyLocked}");
            Debug.Log($"MovementSystem.Velocity: {movementSystem.Velocity}");
        }

        Debug.Log($"InputSystem.IsInputLocked: {(InputSystem.Instance != null ? InputSystem.Instance.IsInputLocked : false)}");
        Debug.Log($"Cursor.visible: {Cursor.visible}");
    }

    /// <summary>
    /// ContextMenu method for forcing movement system lock.
    /// </summary>
    [ContextMenu("Force Lock Movement")]
    public void ForceLockMovement()
    {
        MovementSystem movementSystem = FindAnyObjectByType<MovementSystem>();
        if (movementSystem != null)
        {
            movementSystem.SetExternalMovementLock(true);
            Debug.Log("🔒 Movement forcibly locked");
        }
    }

    /// <summary>
    /// ContextMenu method for forcing movement system unlock.
    /// </summary>
    [ContextMenu("Force Unlock Movement")]
    public void ForceUnlockMovement()
    {
        MovementSystem movementSystem = FindAnyObjectByType<MovementSystem>();
        if (movementSystem != null)
        {
            movementSystem.SetExternalMovementLock(false);
            Debug.Log("🔓 Movement forcibly unlocked");
        }
    }
}