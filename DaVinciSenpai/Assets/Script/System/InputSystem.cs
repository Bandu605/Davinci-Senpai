// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/InputSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Centralized input management system that handles all player input processing.
/// Implements the Singleton pattern to provide global access to input state and events.
/// Distinguishes between system inputs (always active) and gameplay inputs (context-sensitive).
/// </summary>
public class InputSystem : MonoBehaviour
{
    [Header("Input Settings")]
    /// <summary>
    /// Reference to the ScriptableObject containing all input configuration.
    /// Defines key bindings, sensitivity, and other input parameters.
    /// </summary>
    [SerializeField] private InputSettings inputSettings;

    // Event delegates for various input actions
    /// <summary>
    /// Event triggered when the interact key is pressed.
    /// </summary>
    public System.Action OnInteractPressed;

    /// <summary>
    /// Event triggered when the jump key is pressed.
    /// </summary>
    public System.Action OnJumpPressed;

    /// <summary>
    /// Event triggered when the crouch key is toggled.
    /// </summary>
    public System.Action OnCrouchToggled;

    /// <summary>
    /// Event triggered when the run key starts being held down.
    /// </summary>
    public System.Action OnRunStarted;

    /// <summary>
    /// Event triggered when the run key is released.
    /// </summary>
    public System.Action OnRunEnded;

    /// <summary>
    /// Event triggered when the inventory toggle key is pressed.
    /// </summary>
    public System.Action OnInventoryToggled;

    /// <summary>
    /// Event triggered when the view toggle key is pressed.
    /// </summary>
    public System.Action OnToggleView;

    /// <summary>
    /// Event triggered when the cursor unlock key is pressed.
    /// </summary>
    public System.Action OnToggleCursor;

    /// <summary>
    /// Singleton instance of InputSystem for global access.
    /// </summary>
    public static InputSystem Instance { get; private set; }

    /// <summary>
    /// Public accessor for the input settings configuration.
    /// </summary>
    public InputSettings InputSettings => inputSettings;

    [Header("Input Lock")]
    /// <summary>
    /// Internal flag indicating whether all gameplay input is currently locked.
    /// When true, most input processing is skipped.
    /// </summary>
    [SerializeField] private bool isInputLocked = false;

    /// <summary>
    /// Public read-only accessor for input lock state.
    /// </summary>
    public bool IsInputLocked => isInputLocked;

    /// <summary>
    /// Tracks whether the player was running before input was locked.
    /// Used to properly end running state when input is locked.
    /// </summary>
    private bool wasRunning = false;

    /// <summary>
    /// Reference to the InventoryManager to check inventory open state.
    /// </summary>
    private InventoryManager inventoryManager;

    /// <summary>
    /// Initializes the singleton instance and validates input settings.
    /// Called when the GameObject is first instantiated.
    /// </summary>
    void Awake()
    {
        Debug.Log("🔧 InputSystem Awake called");

        // Singleton pattern implementation
        if (Instance == null)
        {
            Instance = this;
            Debug.Log("✅ InputSystem Singleton created");

            // Validate and load input settings
            if (inputSettings == null)
            {
                Debug.LogError("❌ InputSettings not assigned in Inspector!");
                inputSettings = CreateDefaultSettings();
            }
            else
            {
                Debug.Log($"✅ InputSettings loaded: RunKey={inputSettings.runKey}, CrouchKey={inputSettings.crouchToggleKey}");
            }
        }
        else
        {
            Debug.Log("❌ InputSystem duplicate - destroying");
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Initializes component references after Awake.
    /// Called when the GameObject starts.
    /// </summary>
    private void Start()
    {
        Debug.Log("✅ InputSystem Started");

        // Find the InventoryManager for inventory state checks
        inventoryManager = FindAnyObjectByType<InventoryManager>();
        if (inventoryManager != null)
        {
            Debug.Log("✅ InventoryManager found");
        }
        else
        {
            Debug.LogWarning("⚠️ InventoryManager not found");
        }
    }

    /// <summary>
    /// Creates default input settings when none are assigned in the Inspector.
    /// Prevents null reference errors at runtime.
    /// </summary>
    /// <returns>A new InputSettings instance with default values.</returns>
    private InputSettings CreateDefaultSettings()
    {
        var settings = ScriptableObject.CreateInstance<InputSettings>();
        Debug.LogWarning("⚠️ Default InputSettings created");
        return settings;
    }

    /// <summary>
    /// Gets the current movement input vector based on horizontal and vertical axes.
    /// Returns zero if inventory is open or input is locked.
    /// </summary>
    /// <returns>Normalized movement vector in 3D space.</returns>
    public Vector3 GetMovementInput()
    {
        // If inventory is open OR input is locked, always return zero
        if (IsInventoryOpen() || isInputLocked)
        {
            return Vector3.zero;
        }

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        return new Vector3(horizontal, 0, vertical);
    }

    /// <summary>
    /// Gets the current mouse input with sensitivity and inversion applied.
    /// Returns zero if input is locked.
    /// </summary>
    /// <returns>Mouse movement vector (X for horizontal, Y for vertical).</returns>
    public Vector2 GetMouseInput()
    {
        // If input is locked, always return zero
        if (isInputLocked) return Vector2.zero;

        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        mouseX *= inputSettings.mouseSensitivity;
        mouseY *= inputSettings.mouseSensitivity;

        if (inputSettings.invertY)
        {
            mouseY = -mouseY;
        }

        return new Vector2(mouseX, mouseY);
    }

    /// <summary>
    /// Locks or unlocks all gameplay input. System inputs remain active.
    /// Automatically ends running state when locking input.
    /// </summary>
    /// <param name="locked">True to lock input, false to unlock.</param>
    public void LockInput(bool locked)
    {
        // Avoid applying the same lock state multiple times
        if (isInputLocked == locked)
        {
            Debug.Log($"⌨️ Input already {(locked ? "LOCKED" : "UNLOCKED")} - ignored");
            return;
        }

        isInputLocked = locked;
        Debug.Log($"⌨️ Input {(locked ? "LOCKED" : "UNLOCKED")}");

        // If locking input while running, end the running state
        if (locked && wasRunning)
        {
            OnRunEnded?.Invoke();
            wasRunning = false;
        }
    }

    /// <summary>
    /// Main update loop that processes all input every frame.
    /// Separates system inputs (always processed) from gameplay inputs (context-sensitive).
    /// </summary>
    private void Update()
    {
        // SYSTEM INPUTS ALWAYS WORK (inventory, view toggle, cursor)
        // This allows closing inventory even when it's open
        ProcessSystemInputs();

        // Other inputs are blocked if isInputLocked is true
        if (isInputLocked) return;

        ProcessGameplayInputs();
    }

    /// <summary>
    /// Processes system-level inputs that should always be active regardless of game state.
    /// </summary>
    private void ProcessSystemInputs()
    {
        // These inputs ALWAYS work, even when inventory is open or input is locked

        if (Input.GetKeyDown(inputSettings.openInventory))
        {
            Debug.Log($"🎯 INVENTORY key pressed: {inputSettings.openInventory}");
            OnInventoryToggled?.Invoke();
        }

        if (Input.GetKeyDown(inputSettings.toggleViewKey))
        {
            Debug.Log("🎯 TOGGLE VIEW key pressed");
            OnToggleView?.Invoke();
        }

        if (Input.GetKeyDown(inputSettings.unlockCursorKey))
        {
            Debug.Log("🎯 UNLOCK CURSOR key pressed");
            OnToggleCursor?.Invoke();
        }
    }

    /// <summary>
    /// Processes gameplay inputs that are context-sensitive and can be blocked.
    /// </summary>
    private void ProcessGameplayInputs()
    {
        ProcessInteractionInput();
        ProcessMovementInput();
        ProcessRunningState();
    }

    /// <summary>
    /// Processes interaction-related inputs (interact key).
    /// </summary>
    private void ProcessInteractionInput()
    {
        // IF INVENTORY IS OPEN OR INPUT IS LOCKED, BLOCK ALL INTERACTIONS
        if (IsInventoryOpen() || isInputLocked)
        {
            return;
        }

        if (Input.GetKeyDown(inputSettings.interactKey))
        {
            Debug.Log("🎯 INTERACT key pressed");
            OnInteractPressed?.Invoke();
        }
    }

    /// <summary>
    /// Processes movement-related inputs (jump and crouch).
    /// </summary>
    private void ProcessMovementInput()
    {
        // If inventory is open or input is locked, block movement and jump inputs
        if (IsInventoryOpen() || isInputLocked)
        {
            return;
        }

        if (Input.GetKeyDown(inputSettings.jumpKey))
        {
            Debug.Log("🎯 JUMP key pressed");
            OnJumpPressed?.Invoke();
        }

        if (Input.GetKeyDown(inputSettings.crouchToggleKey))
        {
            Debug.Log("🎯 CROUCH key pressed");
            OnCrouchToggled?.Invoke();
        }
    }

    /// <summary>
    /// Processes running state input and manages run start/end events.
    /// </summary>
    private void ProcessRunningState()
    {
        // If inventory is open or input is locked, block running state
        if (IsInventoryOpen() || isInputLocked)
        {
            // If was running, stop it
            if (wasRunning)
            {
                OnRunEnded?.Invoke();
                wasRunning = false;
            }
            return;
        }

        bool runningPressed = Input.GetKey(inputSettings.runKey);

        if (runningPressed && !wasRunning)
        {
            Debug.Log("🎯 RUN START key pressed");
            OnRunStarted?.Invoke();
            wasRunning = true;
        }
        else if (!runningPressed && wasRunning)
        {
            Debug.Log("🎯 RUN END key released");
            OnRunEnded?.Invoke();
            wasRunning = false;
        }
    }

    /// <summary>
    /// Helper method to check if the inventory is currently open.
    /// </summary>
    /// <returns>True if inventory is open, false otherwise.</returns>
    private bool IsInventoryOpen()
    {
        // If we have a reference to InventoryManager, use it
        if (inventoryManager != null)
        {
            return inventoryManager.IsInventoryOpen;
        }

        // Otherwise try to find it
        inventoryManager = FindAnyObjectByType<InventoryManager>();
        return inventoryManager != null && inventoryManager.IsInventoryOpen;
    }

    // ============================================================================
    // PUBLIC INPUT STATE GETTERS
    // ============================================================================

    /// <summary>
    /// Gets the current state of the run key.
    /// </summary>
    /// <returns>True if run key is currently held down and input is allowed.</returns>
    public bool GetRunKey()
    {
        // If inventory is open or input is locked, always return false
        if (IsInventoryOpen() || isInputLocked)
        {
            return false;
        }

        return Input.GetKey(inputSettings.runKey);
    }

    /// <summary>
    /// Gets the frame when the run key was first pressed.
    /// </summary>
    /// <returns>True if run key was pressed this frame and input is allowed.</returns>
    public bool GetRunKeyDown()
    {
        // If inventory is open or input is locked, always return false
        if (IsInventoryOpen() || isInputLocked)
        {
            return false;
        }

        return Input.GetKeyDown(inputSettings.runKey);
    }

    /// <summary>
    /// Gets the frame when the run key was released.
    /// </summary>
    /// <returns>True if run key was released this frame and input is allowed.</returns>
    public bool GetRunKeyUp()
    {
        // If inventory is open or input is locked, always return false
        if (IsInventoryOpen() || isInputLocked)
        {
            return false;
        }

        return Input.GetKeyUp(inputSettings.runKey);
    }

    /// <summary>
    /// Gets the frame when the jump key was pressed.
    /// </summary>
    /// <returns>True if jump key was pressed this frame and input is allowed.</returns>
    public bool GetJumpKeyDown()
    {
        // If inventory is open or input is locked, always return false
        if (IsInventoryOpen() || isInputLocked)
        {
            return false;
        }

        return Input.GetKeyDown(inputSettings.jumpKey);
    }

    /// <summary>
    /// Gets the frame when the crouch key was pressed.
    /// </summary>
    /// <returns>True if crouch key was pressed this frame and input is allowed.</returns>
    public bool GetCrouchKeyDown()
    {
        // If inventory is open or input is locked, always return false
        if (IsInventoryOpen() || isInputLocked)
        {
            return false;
        }

        return Input.GetKeyDown(inputSettings.crouchToggleKey);
    }

    /// <summary>
    /// Gets the frame when the interact key was pressed.
    /// </summary>
    /// <returns>True if interact key was pressed this frame and input is allowed.</returns>
    public bool GetInteractKeyDown()
    {
        // If inventory is open or input is locked, always return false
        if (IsInventoryOpen() || isInputLocked)
        {
            return false;
        }

        return Input.GetKeyDown(inputSettings.interactKey);
    }

    /// <summary>
    /// Gets the frame when the inventory key was pressed.
    /// This key works regardless of game state.
    /// </summary>
    /// <returns>True if inventory key was pressed this frame.</returns>
    public bool GetInventoryKeyDown()
    {
        // The inventory key ALWAYS works
        return Input.GetKeyDown(inputSettings.openInventory);
    }

    /// <summary>
    /// Gets the frame when the view toggle key was pressed.
    /// This key works regardless of game state.
    /// </summary>
    /// <returns>True if view toggle key was pressed this frame.</returns>
    public bool GetToggleViewKeyDown()
    {
        // The view toggle key ALWAYS works
        return Input.GetKeyDown(inputSettings.toggleViewKey);
    }

    /// <summary>
    /// Gets the frame when the cursor unlock key was pressed.
    /// This key works regardless of game state.
    /// </summary>
    /// <returns>True if cursor unlock key was pressed this frame.</returns>
    public bool GetUnlockCursorKeyDown()
    {
        // The cursor key ALWAYS works
        return Input.GetKeyDown(inputSettings.unlockCursorKey);
    }

    /// <summary>
    /// Checks if the input system is properly initialized and working.
    /// </summary>
    /// <returns>True if the system is initialized with valid settings.</returns>
    public bool IsWorking()
    {
        return Instance != null && inputSettings != null;
    }

    // ============================================================================
    // DEBUG AND EDITOR UTILITIES
    // ============================================================================

    /// <summary>
    /// Toggles the input lock state. Available as a Unity Context Menu item.
    /// </summary>
    [ContextMenu("Toggle Input Lock")]
    public void ToggleInputLock()
    {
        LockInput(!isInputLocked);
    }

    /// <summary>
    /// Outputs current input system state to the console for debugging.
    /// </summary>
    [ContextMenu("Debug Input State")]
    public void DebugInputState()
    {
        Debug.Log("=== 🎮 INPUT SYSTEM DEBUG ===");
        Debug.Log($"Input Locked: {isInputLocked}");
        Debug.Log($"Inventory Open: {IsInventoryOpen()}");
        Debug.Log($"Run Key Pressed: {Input.GetKey(inputSettings.runKey)}");
        Debug.Log($"Movement Input: {GetMovementInput()}");
        Debug.Log($"Mouse Input: {GetMouseInput()}");
        Debug.Log($"Was Running: {wasRunning}");
        Debug.Log($"OnInteractPressed subscribers: {OnInteractPressed?.GetInvocationList().Length ?? 0}");
        Debug.Log($"OnJumpPressed subscribers: {OnJumpPressed?.GetInvocationList().Length ?? 0}");
        Debug.Log($"OnRunStarted subscribers: {OnRunStarted?.GetInvocationList().Length ?? 0}");
        Debug.Log($"OnCrouchToggled subscribers: {OnCrouchToggled?.GetInvocationList().Length ?? 0}");
    }

    /// <summary>
    /// Sets the mouse sensitivity value with clamping.
    /// </summary>
    /// <param name="sensitivity">New sensitivity value (0.1 to 10).</param>
    public void SetMouseSensitivity(float sensitivity)
    {
        if (inputSettings != null)
        {
            inputSettings.mouseSensitivity = Mathf.Clamp(sensitivity, 0.1f, 10f);
        }
    }

    /// <summary>
    /// Sets the Y-axis inversion setting.
    /// </summary>
    /// <param name="invert">True to invert Y-axis mouse movement.</param>
    public void SetInvertY(bool invert)
    {
        if (inputSettings != null)
        {
            inputSettings.invertY = invert;
        }
    }
}