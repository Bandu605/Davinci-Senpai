// -----------------------------------------------------------------------------------------
// File: Script/Systems/MovementSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MovementSystem : MonoBehaviour
{
    [Header("Movement Settings")]
    // Base walking speed
    [SerializeField] private float baseSpeed = 5f;

    // Speed multiplier when running
    [SerializeField] private float runMultiplier = 1.8f;

    // Speed multiplier when crouching
    [SerializeField] private float crouchMultiplier = 0.4f;

    // Upward velocity applied when jumping
    [SerializeField] private float jumpForce = 8f;

    // Gravity strength applied over time
    [SerializeField] private float gravity = 20f;

    // How much movement control is allowed while in the air (0..1)
    [SerializeField] private float airControl = 0.8f;

    [Header("Physics Push Settings")]
    // Base impulse force used to push rigidbodies on the MovableObject layer
    [SerializeField] private float pushPower = 10.0f;

    // Additional multiplier applied to push force while running
    [SerializeField] private float runPushMultiplier = 2.0f;

    // Additional multiplier applied to push force while crouching
    [SerializeField] private float crouchPushMultiplier = 0.3f;

    [Header("Jump Momentum Settings")]
    // Extra forward momentum multiplier applied when jumping while moving forward
    [SerializeField] private float forwardJumpMultiplier = 1.5f;

    // Extra multiplier applied on top of forwardJumpMultiplier while running
    [SerializeField] private float runJumpMultiplier = 2.0f;

    [Header("Jump Responsiveness")]
    // Enables "coyote time" (jump shortly after leaving ground)
    [SerializeField] private bool enableCoyoteTime = true;

    // Duration of coyote time window (seconds)
    [SerializeField] private float coyoteTime = 0.1f;

    // Enables jump buffering (queue a jump input slightly before landing)
    [SerializeField] private bool enableJumpBuffering = true;

    // Duration of jump buffer window (seconds)
    [SerializeField] private float jumpBufferTime = 0.1f;

    [Header("Dependencies")]
    // Input system used to read movement input and register jump/run/crouch events
    [SerializeField] private InputSystem inputSystem;

    // CharacterController component used for movement and grounded checks
    private CharacterController controller;

    // Previous frame position used to compute currentVelocity
    private Vector3 lastPosition;

    // Actual measured velocity derived from transform delta / deltaTime
    private Vector3 currentVelocity;

    // Cached layer index for "MovableObject" (used for push interactions)
    private int movableLayer;

    // Public movement state flags (read-only outside)
    public bool IsMoving { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsCrouching { get; private set; }
    public bool IsJumping { get; private set; }
    public bool IsGrounded { get; private set; }

    // Exposes current movement velocity vector (internal "velocity" field)
    public Vector3 Velocity => velocity;

    // True when another system has locked movement (e.g., interaction, dialogue, inventory)
    public bool IsExternallyLocked => isExternallyLocked;

    // Convenience property: movement is allowed only if not externally locked
    public bool CanMove => !isExternallyLocked;

    // The velocity used by CharacterController.Move (x/z for movement, y for gravity/jump)
    private Vector3 velocity;

    // Current multiplier applied to baseSpeed based on run/crouch state
    private float currentSpeedMultiplier = 1f;

    // Cached movement input vector (local input space)
    private Vector3 movementInput;

    // External lock flag (when true, movement input is ignored and horizontal velocity is reset)
    private bool isExternallyLocked = false;

    // Tracks whether we were locked last frame to trigger input resets after unlock
    private bool wasLockedLastFrame = false;

    // Jump responsiveness variables
    // Counts down after leaving ground (coyote time)
    private float coyoteTimeCounter;

    // Counts down after pressing jump (jump buffer)
    private float jumpBufferCounter;

    // True when a jump has been requested (non-buffer mode)
    private bool jumpRequested;

    // Platform tracking: velocity that should be added while standing on moving platforms
    private Vector3 platformVelocity;

    private void Awake()
    {
        // Cache CharacterController component and initial position for velocity calculation
        controller = GetComponent<CharacterController>();
        lastPosition = transform.position;

        // Look up the "MovableObject" layer by name (for push interactions)
        movableLayer = LayerMask.NameToLayer("MovableObject");
        if (movableLayer == -1)
        {
            Debug.LogError("❌ Layer 'MovableObject' not found! Create it in Edit > Project Settings > Tags and Layers");
        }
        else
        {
            Debug.Log($"✅ MovableObject layer found: {movableLayer}");
        }

        // Auto-assign InputSystem if not set in Inspector
        if (inputSystem == null)
            inputSystem = InputSystem.Instance;
    }

    private void OnEnable()
    {
        // Subscribe to input events
        if (inputSystem != null)
        {
            inputSystem.OnJumpPressed += OnJumpPressed;
            inputSystem.OnCrouchToggled += ToggleCrouch;
            inputSystem.OnRunStarted += StartRunning;
            inputSystem.OnRunEnded += StopRunning;
        }
    }

    private void OnDisable()
    {
        // Unsubscribe from input events
        if (inputSystem != null)
        {
            inputSystem.OnJumpPressed -= OnJumpPressed;
            inputSystem.OnCrouchToggled -= ToggleCrouch;
            inputSystem.OnRunStarted -= StartRunning;
            inputSystem.OnRunEnded -= StopRunning;
        }
    }

    private void Update()
    {
        // Emergency lock behavior:
        // If externally locked, stop horizontal movement immediately and only apply gravity.
        if (isExternallyLocked)
        {
            // Keep Y velocity (gravity), reset X/Z to prevent drift while locked
            velocity = new Vector3(0, velocity.y, 0);
            movementInput = Vector3.zero;

            // Force public states to a neutral state
            IsMoving = false;
            IsRunning = false;

            // Mark that we were locked this frame
            wasLockedLastFrame = true;

            // Force reset jump buffering/request while locked
            jumpRequested = false;
            jumpBufferCounter = 0;

            // Still apply gravity and move controller (so the player can fall while locked)
            ApplyGravity();
            controller.Move(velocity * Time.deltaTime);

            // Periodic debug print while locked (about once per second at 60fps)
            if (Time.frameCount % 60 == 0)
            {
                Debug.Log($"🔒 MOVEMENT LOCKED - Velocity: {velocity}, Input: {movementInput}");
            }

            // Skip the rest of the update logic while locked
            return;
        }

        // If we were locked last frame and now unlocked, reset input-related state
        if (wasLockedLastFrame && !isExternallyLocked)
        {
            ResetInputState();
            wasLockedLastFrame = false;
        }

        // Measure current velocity based on transform delta
        CalculateCurrentVelocity();

        // Update coyote time and jump buffer counters
        HandleJumpTimers();

        // Process movement input into velocity.x / velocity.z
        HandleMovement();

        // Apply gravity to velocity.y
        ApplyGravity();

        // Update grounded state
        CheckGrounded();

        // Apply platform velocity while grounded (moving platforms support)
        if (IsGrounded && platformVelocity != Vector3.zero)
        {
            controller.Move(platformVelocity * Time.deltaTime);
        }

        // If jump was requested or buffered, attempt to jump
        if (jumpRequested || jumpBufferCounter > 0)
        {
            TryJump();
        }

        // Apply final movement with CharacterController
        controller.Move(velocity * Time.deltaTime);

        // Reset platform velocity after applying it this frame
        platformVelocity = Vector3.zero;
    }

    private void ResetMovementState()
    {
        // Resets movement states when locked:
        // - Clears horizontal movement
        // - Clears input
        // - Clears jump buffer/request
        // - Still applies gravity
        velocity = new Vector3(0, velocity.y, 0);
        movementInput = Vector3.zero;
        IsMoving = false;
        IsRunning = false;

        jumpRequested = false;
        jumpBufferCounter = 0;

        ApplyGravity();
        controller.Move(velocity * Time.deltaTime);
    }

    [ContextMenu("Force Reset Movement")]
    public void ForceResetMovement()
    {
        // Hard reset of motion + state flags (editor/debug utility)
        velocity = Vector3.zero;
        movementInput = Vector3.zero;
        IsMoving = false;
        IsRunning = false;
        IsCrouching = false;
        IsJumping = false;

        // Reset jump-related buffers/counters
        jumpRequested = false;
        jumpBufferCounter = 0;
        coyoteTimeCounter = 0;

        Debug.Log("🔄 MOVEMENT FORCE RESET");
    }

    private void ResetInputState()
    {
        // Resets input-related state when transitioning from locked -> unlocked
        movementInput = Vector3.zero;
        jumpRequested = false;
        jumpBufferCounter = 0;

        // If InputSystem supports explicit state resets, call it here (currently not used)
        if (inputSystem != null)
        {
            // inputSystem.ResetInputStates();
        }

        Debug.Log("🔄 Input states reset after movement unlock");
    }

    private void CalculateCurrentVelocity()
    {
        // Compute velocity based on positional delta
        currentVelocity = (transform.position - lastPosition) / Time.deltaTime;
        lastPosition = transform.position;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Do not push objects while externally locked
        if (isExternallyLocked) return;

        HandleMovableObjectCollision(other);
    }

    private void OnTriggerStay(Collider other)
    {
        // Do not push objects while externally locked
        if (isExternallyLocked) return;

        HandleMovableObjectCollision(other);
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Do not push objects while externally locked
        if (isExternallyLocked) return;

        HandleMovableObjectCollision(hit.collider);
    }

    private void HandleMovableObjectCollision(Collider other)
    {
        // Check if the collided object is on the "MovableObject" layer
        if (other.gameObject.layer == movableLayer)
        {
            Rigidbody hitRigidbody = other.attachedRigidbody;

            // Skip if there is no rigidbody or it's kinematic (cannot be pushed)
            if (hitRigidbody == null || hitRigidbody.isKinematic)
                return;

            // Compute push direction based on player movement (ignore vertical component)
            Vector3 pushDirection = new Vector3(currentVelocity.x, 0, currentVelocity.z).normalized;

            // If player is nearly not moving, fallback to forward direction
            if (pushDirection.magnitude < 0.1f)
                pushDirection = transform.forward;

            // Compute push force based on current speed (clamped)
            float currentPushForce = pushPower * Mathf.Clamp(currentVelocity.magnitude, 0.5f, 3f);

            // Modify push force based on run/crouch state
            if (IsRunning)
                currentPushForce *= runPushMultiplier;
            else if (IsCrouching)
                currentPushForce *= crouchPushMultiplier;

            // Apply impulse force to the rigidbody
            hitRigidbody.AddForce(pushDirection * currentPushForce, ForceMode.Impulse);

            Debug.Log($"🔵 Pushing object: {other.gameObject.name} with force: {pushDirection * currentPushForce} (Layer: {other.gameObject.layer})");
        }
    }

    private void HandleJumpTimers()
    {
        // Coyote Time: allow jumping shortly after leaving the ground
        if (IsGrounded)
        {
            coyoteTimeCounter = enableCoyoteTime ? coyoteTime : 0;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        // Jump Buffer: allow queueing a jump shortly before landing
        if (jumpBufferCounter > 0)
        {
            jumpBufferCounter -= Time.deltaTime;
        }
    }

    private void HandleMovement()
    {
        // If externally locked, do not process movement input
        if (isExternallyLocked)
        {
            movementInput = Vector3.zero;
            IsMoving = false;
            return;
        }

        // Read movement input from InputSystem; fallback to legacy Unity input axes
        movementInput = inputSystem?.GetMovementInput() ??
                        new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));

        // Update movement state flag
        IsMoving = movementInput.magnitude > 0.1f;

        // Convert local input to world direction based on character orientation
        Vector3 moveDirection = transform.TransformDirection(movementInput.normalized);

        // Compute final speed with multiplier
        float speed = baseSpeed * currentSpeedMultiplier;

        // Reduce control while airborne
        if (!IsGrounded)
            speed *= airControl;

        // Write horizontal velocity components used by controller.Move
        velocity.x = moveDirection.x * speed;
        velocity.z = moveDirection.z * speed;
    }

    private void ApplyGravity()
    {
        // If grounded and moving downward, keep a small downward force to stick to ground
        if (IsGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
            IsJumping = false;
        }
        else
        {
            // Apply gravity while airborne
            velocity.y -= gravity * Time.deltaTime;
        }
    }

    private void CheckGrounded()
    {
        // Ground check using CharacterController + a small raycast
        IsGrounded = controller.isGrounded ||
                     Physics.Raycast(transform.position, Vector3.down, 0.2f);
    }

    // --- PLATFORM SUPPORT ---

    /// <summary>
    /// Sets a platform velocity to be applied this frame while grounded.
    /// (Typically called by a moving platform script.)
    /// </summary>
    public void SetPlatformVelocity(Vector3 velocity)
    {
        platformVelocity = velocity;
    }

    /// <summary>
    /// Locks or unlocks movement from external systems (dialogue, interaction, UI, etc.).
    /// </summary>
    public void SetExternalMovementLock(bool locked)
    {
        // Avoid applying the same lock state multiple times
        if (isExternallyLocked == locked) return;

        isExternallyLocked = locked;

        if (locked)
        {
            // Reset horizontal movement while locked
            velocity = new Vector3(0, velocity.y, 0);
            movementInput = Vector3.zero;
            IsMoving = false;
            IsRunning = false;

            // Clear jump buffers when movement is locked
            jumpRequested = false;
            jumpBufferCounter = 0;

            Debug.Log($"🔒 Movement locked: {locked}");
        }
        else
        {
            // When unlocking, clear this flag so Update() can handle state reset cleanly
            wasLockedLastFrame = false;
            Debug.Log("🔓 Movement unlocked");
        }
    }

    private void OnJumpPressed()
    {
        // Ignore jump requests while movement is locked
        if (isExternallyLocked)
        {
            jumpRequested = false;
            jumpBufferCounter = 0;
            return;
        }

        // Use jump buffering if enabled, otherwise set immediate request flag
        if (enableJumpBuffering)
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpRequested = true;
        }
    }

    private void TryJump()
    {
        // Jump conditions:
        // - grounded OR within coyote time window
        // - not crouching
        // - not externally locked
        bool canJump = (IsGrounded || coyoteTimeCounter > 0) &&
                      !IsCrouching &&
                      !isExternallyLocked;

        if (canJump)
        {
            ExecuteJump();
        }
    }

    private void ExecuteJump()
    {
        // Apply upward velocity and mark jumping state
        velocity.y = jumpForce;
        IsJumping = true;

        // Reset jump timers/buffers after jump executes
        coyoteTimeCounter = 0;
        jumpBufferCounter = 0;
        jumpRequested = false;

        // Add horizontal momentum if moving
        ApplyJumpMomentum();
    }

    private void ApplyJumpMomentum()
    {
        // Add extra forward momentum to the jump when player is moving
        if (movementInput.magnitude > 0.1f)
        {
            Vector3 horizontalMovement = new Vector3(movementInput.x, 0, movementInput.z).normalized;
            Vector3 worldDirection = transform.TransformDirection(horizontalMovement);

            float momentumMultiplier = forwardJumpMultiplier;
            if (IsRunning) momentumMultiplier *= runJumpMultiplier;

            velocity.x += worldDirection.x * baseSpeed * momentumMultiplier;
            velocity.z += worldDirection.z * baseSpeed * momentumMultiplier;
        }
    }

    private void ToggleCrouch()
    {
        // Do not allow crouch toggling while externally locked
        if (isExternallyLocked) return;

        // Toggle crouch state
        IsCrouching = !IsCrouching;

        // If crouching, force running off
        if (IsCrouching && IsRunning) IsRunning = false;

        // Update speed and controller capsule values
        UpdateSpeedMultiplier();
        UpdateCrouchState();
    }

    private void StartRunning()
    {
        // Do not allow running while locked or crouching
        if (isExternallyLocked || IsCrouching) return;

        IsRunning = true;
        UpdateSpeedMultiplier();
    }

    private void StopRunning()
    {
        IsRunning = false;
        UpdateSpeedMultiplier();
    }

    private void UpdateSpeedMultiplier()
    {
        // Choose movement speed multiplier based on crouch/run state
        currentSpeedMultiplier = IsCrouching ? crouchMultiplier :
                                IsRunning ? runMultiplier : 1f;
    }

    private void UpdateCrouchState()
    {
        // Modify character controller capsule to match crouch/stand height
        if (IsCrouching)
        {
            controller.height = 1.0f;
            controller.center = new Vector3(0, 0.5f, 0);
        }
        else
        {
            controller.height = 2.0f;
            controller.center = new Vector3(0, 1.0f, 0);
        }
    }

    [ContextMenu("Debug Movement State")]
    public void DebugMovementState()
    {
        // Editor/debug snapshot of movement-related state
        Debug.Log("=== 🏃 MOVEMENT DEBUG ===");
        Debug.Log($"Grounded: {IsGrounded}");
        Debug.Log($"Moving: {IsMoving}");
        Debug.Log($"Running: {IsRunning}");
        Debug.Log($"Crouching: {IsCrouching}");
        Debug.Log($"Jumping: {IsJumping}");
        Debug.Log($"Velocity: {velocity}");
        Debug.Log($"Platform Velocity: {platformVelocity}");
        Debug.Log($"External Lock: {isExternallyLocked}");
        Debug.Log($"Movement Input: {movementInput}");
        Debug.Log($"Was Locked Last Frame: {wasLockedLastFrame}");
    }
}