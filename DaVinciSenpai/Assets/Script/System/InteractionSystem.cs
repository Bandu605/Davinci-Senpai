// -----------------------------------------------------------------------------------------
// File: Script/Systems/InteractionSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections;

/// <summary>
/// Main interaction controller:
/// - Listens for interact input
/// - Selects the best interaction target (priority manager or fallback aura)
/// - Locks input/movement during interaction
/// - Triggers animations and executes IInteractable.Interact()
/// - Provides debug utilities and state queries
/// </summary>
public class InteractionSystem : MonoBehaviour
{
    [Header("Dependencies")]
    // Input system used to detect interaction input and lock/unlock controls
    [SerializeField] private InputSystem inputSystem;

    // Movement system used to check grounded/moving state and to lock movement externally
    [SerializeField] private MovementSystem movementSystem;

    // Aura used as fallback to find closest interactables/pickables when PriorityInteractionManager is missing
    [SerializeField] private InteractionAura interactionAura;

    // Animator used to play interact/pickup animations (if null, interaction executes immediately)
    [SerializeField] private Animator animator;

    [Header("Priority System")]
    // Priority manager that decides which interactable should be targeted first
    [SerializeField] private PriorityInteractionManager priorityManager;

    [Header("Settings")]
    // Cooldown between interaction attempts (prevents spamming)
    [SerializeField] private float interactionCooldown = 0.3f;

    [Header("Audio Events")]
    // Event fired when a pickup interaction occurs (hook for audio system)
    public System.Action OnPickup;

    // Event fired when a non-pickup interaction occurs (hook for audio system)
    public System.Action OnInteract;

    // Animator trigger names used for interaction animations
    private const string INTERACT_TRIGGER = "Interact";
    private const string PICKUP_TRIGGER = "Pickup";

    // Current selected interaction target (IInteractable interface)
    private IInteractable currentTarget;

    // True while an interaction is in progress
    private bool isInteracting;

    // Timestamp of the last interaction start (used for cooldown/progress tracking)
    private float lastInteractionTime;

    // Public read-only state accessor: whether the system is currently interacting
    public bool IsInteracting => isInteracting;

    // Public read-only accessor: current interaction target (can be null)
    public IInteractable CurrentTarget => currentTarget;

    private void Start()
    {
        // Ensure the priority manager exists (find or auto-create)
        InitializePriorityManager();
        Debug.Log("[INTERACTION] InteractionSystem initialized");
    }

    /// <summary>
    /// Ensures priorityManager is assigned:
    /// - If not set in Inspector, searches in scene
    /// - If still missing, creates a new PriorityInteractionManager GameObject
    /// </summary>
    private void InitializePriorityManager()
    {
        if (priorityManager == null)
        {
            priorityManager = FindObjectOfType<PriorityInteractionManager>();
            if (priorityManager == null)
            {
                Debug.LogWarning("[INTERACTION] PriorityInteractionManager not found - creating automatically");
                GameObject managerObj = new GameObject("PriorityInteractionManager");
                priorityManager = managerObj.AddComponent<PriorityInteractionManager>();
            }
        }
    }

    private void OnEnable()
    {
        // Subscribe to interact input event
        if (inputSystem != null)
        {
            inputSystem.OnInteractPressed += OnInteractInput;
        }
    }

    private void OnDisable()
    {
        // Unsubscribe from interact input event
        if (inputSystem != null)
        {
            inputSystem.OnInteractPressed -= OnInteractInput;
        }
    }

    /// <summary>
    /// Called when the player presses the interact input.
    /// Handles cooldown, dialogue checks, and interaction gating.
    /// </summary>
    private void OnInteractInput()
    {
        // Prevent interaction spam using a cooldown
        if (Time.time - lastInteractionTime < interactionCooldown)
        {
            Debug.Log("[INTERACTION] Interaction on cooldown");
            return;
        }

        // Do not interact while a dialogue is active
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
        {
            Debug.Log("[INTERACTION] Dialogue active - skipping interaction");
            return;
        }

        // If interaction conditions are met, start interaction
        if (CanInteract())
        {
            StartInteraction();
        }
        else
        {
            Debug.Log("[INTERACTION] Cannot interact - conditions not met");
        }
    }

    /// <summary>
    /// Validates whether an interaction can start:
    /// - not already interacting
    /// - player is grounded
    /// - a valid target exists
    /// </summary>
    private bool CanInteract()
    {
        bool canInteract = !isInteracting &&
                          movementSystem.IsGrounded &&
                          GetInteractionTarget() != null;

        // Detailed debug log for interaction gating
        Debug.Log($"[INTERACTION] CanInteract: {canInteract} (Interacting: {isInteracting}, Grounded: {movementSystem.IsGrounded}, Target: {GetInteractionTarget() != null})");
        return canInteract;
    }

    /// <summary>
    /// Returns the current interaction target using PriorityInteractionManager if available,
    /// otherwise falls back to the InteractionAura closest-object search.
    /// </summary>
    private IInteractable GetInteractionTarget()
    {
        if (priorityManager != null)
        {
            return priorityManager.GetCurrentInteractable();
        }

        Debug.LogWarning("[INTERACTION] Using fallback system - PriorityManager not available");
        return GetInteractionTargetFallback();
    }

    /// <summary>
    /// Fallback selection:
    /// - first tries closest pickable
    /// - then closest interactable
    /// </summary>
    private IInteractable GetInteractionTargetFallback()
    {
        // Try pickable objects first
        GameObject pickableObj = interactionAura?.GetClosestPickable();
        if (pickableObj != null)
        {
            return pickableObj.GetComponent<IInteractable>();
        }

        // If no pickable found, try interactables
        GameObject interactableObj = interactionAura?.GetClosestInteractable();
        if (interactableObj != null)
        {
            return interactableObj.GetComponent<IInteractable>();
        }

        return null;
    }

    /// <summary>
    /// Starts an interaction:
    /// - assigns currentTarget
    /// - locks input + movement
    /// - triggers animation (or executes immediately if no animator)
    /// </summary>
    private void StartInteraction()
    {
        // Resolve target at the moment interaction begins
        currentTarget = GetInteractionTarget();
        if (currentTarget == null)
        {
            Debug.LogWarning("[INTERACTION] No valid target for interaction");
            return;
        }

        // Mark interaction as active and register last start time
        isInteracting = true;
        lastInteractionTime = Time.time;

        // Lock input and movement while interacting
        if (inputSystem != null)
        {
            inputSystem.LockInput(true);
        }
        movementSystem.SetExternalMovementLock(true);

        // Choose which animation trigger to use based on target type
        string animationTrigger = (currentTarget is IPickable) ? PICKUP_TRIGGER : INTERACT_TRIGGER;

        // If we have an animator, trigger the animation; otherwise execute immediately
        if (animator != null)
        {
            animator.SetTrigger(animationTrigger);
            Debug.Log($"[INTERACTION] Animation triggered: {animationTrigger}");
        }
        else
        {
            ExecuteInteraction();
        }

        Debug.Log($"[INTERACTION] Interaction started with: {currentTarget.InteractionText}");
    }

    /// <summary>
    /// Executes the interaction logic (typically called by an animation event).
    /// - Fires audio events
    /// - Calls IInteractable.Interact()
    /// - Ensures completion is handled even if errors occur
    /// </summary>
    public void ExecuteInteraction()
    {
        if (currentTarget == null)
        {
            Debug.LogError("[INTERACTION] ExecuteInteraction called but currentTarget is null!");
            CompleteInteraction();
            return;
        }

        Debug.Log($"[INTERACTION] Executing interaction with: {currentTarget.InteractionText}");

        try
        {
            // Fire the appropriate audio event based on interaction type
            if (currentTarget is IPickable)
            {
                OnPickup?.Invoke();
                Debug.Log("[INTERACTION] Pickup audio event triggered");
            }
            else
            {
                OnInteract?.Invoke();
                Debug.Log("[INTERACTION] Interact audio event triggered");
            }

            // Perform the actual interaction
            currentTarget.Interact();
        }
        catch (System.Exception e)
        {
            // Defensive logging: keep game running and report the error
            Debug.LogError($"[INTERACTION] Error during interaction: {e.Message}\n{e.StackTrace}");
        }
        finally
        {
            // Interaction completion is always handled here
            CompleteInteraction();
        }
    }

    /// <summary>
    /// Cancels the current interaction (e.g., if player starts moving).
    /// Includes dialogue-aware unlock logic to avoid breaking dialogue locks.
    /// </summary>
    public void CancelInteraction()
    {
        if (isInteracting)
        {
            Debug.LogWarning("[INTERACTION] Interaction cancelled");

            // Dialogue lock check: if dialogue is active, keep systems locked
            bool isDialogueActive = DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive;

            if (!isDialogueActive)
            {
                // Only unlock if dialogue is not active
                if (inputSystem != null)
                {
                    inputSystem.LockInput(false);
                }
                movementSystem.SetExternalMovementLock(false);
            }
            else
            {
                Debug.Log("🔒 Interaction cancelled but dialogue active - keeping lock");
            }

            // Clear interaction state
            isInteracting = false;
            currentTarget = null;
        }
    }

    /// <summary>
    /// Completes an interaction:
    /// - clears interaction flag
    /// - optionally unlocks input/movement depending on dialogue/inventory states
    /// - forces audio unlock via PlayerAudioSystem (if present)
    /// - clears currentTarget
    /// </summary>
    private void CompleteInteraction()
    {
        // If not interacting (already completed/cancelled elsewhere), do nothing
        if (!isInteracting) return;

        isInteracting = false;

        // Determine whether we should unlock systems after interaction
        bool shouldUnlock = true;

        // Check 1: DialogueManager (keep lock if dialogue is active)
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
        {
            shouldUnlock = false;
            Debug.Log("🔒 Dialogue active - keeping systems locked after interaction");
        }

        // Check 2: Inventory (optional lock if inventory is open)
        InventoryManager inventoryManager = FindObjectOfType<InventoryManager>();
        if (inventoryManager != null && inventoryManager.IsInventoryOpen)
        {
            shouldUnlock = false;
            Debug.Log("🔒 Inventory open - keeping systems locked after interaction");
        }

        if (shouldUnlock)
        {
            // Unlock input and movement only when allowed
            if (inputSystem != null)
            {
                inputSystem.LockInput(false);
            }
            movementSystem.SetExternalMovementLock(false);

            Debug.Log("[INTERACTION] Interaction completed - systems unlocked");
        }

        // Audio unlock is handled immediately (PlayerAudioSystem decides what to do)
        PlayerAudioSystem audioSystem = FindObjectOfType<PlayerAudioSystem>();
        audioSystem?.ForceUnlockAudioImmediate();

        // Clear current target reference
        currentTarget = null;

        Debug.Log("[INTERACTION] Interaction completed with audio unlock");
    }

    private void Update()
    {
        // If the player starts moving during interaction, cancel it
        if (isInteracting && movementSystem.IsMoving)
        {
            Debug.Log("[INTERACTION] Movement detected - cancelling interaction");
            CancelInteraction();
        }

        // Debug shortcut
        if (Input.GetKeyDown(KeyCode.F7))
        {
            DebugInteractionState();
        }
    }

    /// <summary>
    /// Prints a detailed snapshot of the interaction system state.
    /// </summary>
    [ContextMenu("Debug Interaction State")]
    public void DebugInteractionState()
    {
        Debug.Log("=== INTERACTION SYSTEM DEBUG ===");
        Debug.Log($"Is Interacting: {isInteracting}");
        Debug.Log($"Current Target: {(currentTarget != null ? currentTarget.InteractionText : "NULL")}");
        Debug.Log($"Last Interaction Time: {Time.time - lastInteractionTime:F2}s ago");
        Debug.Log($"Is Moving: {movementSystem.IsMoving}");
        Debug.Log($"Is Grounded: {movementSystem.IsGrounded}");
        Debug.Log($"Priority Manager: {priorityManager != null}");
        Debug.Log($"Input Locked: {inputSystem?.IsInputLocked ?? false}");
        priorityManager?.DebugInteractables();
    }

    /// <summary>
    /// Forces an interaction to start with a specific target (bypasses normal selection),
    /// as long as the system is not already interacting.
    /// </summary>
    public void ForceInteraction(IInteractable target)
    {
        if (isInteracting) return;

        currentTarget = target;
        StartInteraction();
    }

    /// <summary>
    /// Returns true if a valid interactable is currently available.
    /// </summary>
    public bool HasAvailableInteractable()
    {
        return GetInteractionTarget() != null;
    }

    /// <summary>
    /// Returns the progress of the interaction cooldown as a 0..1 value.
    /// </summary>
    public float GetInteractionProgress()
    {
        if (!isInteracting) return 0f;
        return (Time.time - lastInteractionTime) / interactionCooldown;
    }
}
