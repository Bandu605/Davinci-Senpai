// -----------------------------------------------------------------------------------------
// File: Script/Camera/CameraSystem.cs
// Version: betha 1.2.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections;

/// <summary>
/// Advanced camera management system supporting first-person and third-person perspectives with seamless transitions.
/// Implements comprehensive collision detection for both camera modes, cursor control, and player model visibility management.
/// Features sophisticated height constraints, smooth camera movements, and integration with player systems.
/// Provides professional-grade camera behavior for both immersive and contextual gameplay experiences.
/// </summary>
public class CameraSystem : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private CameraSettings cameraSettings;
    [SerializeField] private InputSystem inputSystem;
    [SerializeField] private MovementSystem movementSystem;

    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Camera playerCamera;

    // Public properties for external system access
    public bool IsFirstPerson { get; private set; } = true;
    public bool IsCameraLocked { get; private set; }

    // Private state variables for camera operation
    private float xRotation = 0f;
    private Transform cameraPivot;
    private Coroutine currentCameraMovement;
    private Vector3 currentTargetOffset;
    private bool isDialogueLocked = false;
    private bool wasCursorLockedBeforeDialogue = false;

    /// <summary>
    /// Initializes camera system with pivot creation, cursor locking, and model visibility setup.
    /// Establishes proper camera hierarchy and initial positioning for immediate functionality.
    /// </summary>
    private void Start()
    {
        CreateCameraPivot();
        LockCursor(true);
        TogglePlayerModelVisibility(!IsFirstPerson);
    }

    /// <summary>
    /// Creates and configures camera pivot as child of player transform for hierarchical control.
    /// Establishes independent rotation center while maintaining player-relative positioning.
    /// Handles camera attachment and initial offset application for immediate correct positioning.
    /// </summary>
    private void CreateCameraPivot()
    {
        // Create pivot object as child of player for hierarchical transformation
        GameObject pivotObj = new GameObject("CameraPivot");
        cameraPivot = pivotObj.transform;
        cameraPivot.SetParent(playerTransform);
        cameraPivot.localPosition = Vector3.zero;
        cameraPivot.localRotation = Quaternion.identity;

        // Setup camera attachment to pivot with proper initial positioning
        if (playerCamera == null)
            playerCamera = Camera.main;

        playerCamera.transform.SetParent(cameraPivot);
        currentTargetOffset = GetCurrentOffset();
        playerCamera.transform.localPosition = currentTargetOffset;
        playerCamera.transform.localRotation = Quaternion.identity;
    }

    /// <summary>
    /// Subscribes to input system events for responsive camera control.
    /// Establishes communication channels for view toggling and cursor management.
    /// </summary>
    private void OnEnable()
    {
        if (inputSystem != null)
        {
            inputSystem.OnToggleView += ToggleViewMode;
            inputSystem.OnToggleCursor += ToggleCursorLock;
        }
    }

    /// <summary>
    /// Unsubscribes from input events to prevent memory leaks and erroneous callbacks.
    /// Maintains clean component lifecycle and prevents null reference exceptions.
    /// </summary>
    private void OnDisable()
    {
        if (inputSystem != null)
        {
            inputSystem.OnToggleView -= ToggleViewMode;
            inputSystem.OnToggleCursor -= ToggleCursorLock;
        }
    }

    /// <summary>
    /// Primary update loop handling mouse look input and crouch state monitoring.
    /// Processes real-time input when camera is not locked by external systems.
    /// Maintains responsive camera control while respecting system constraints.
    /// </summary>
    private void Update()
    {
        // CRITICAL BLOCK: Do not process mouse input during dialogue
        if (isDialogueLocked) return;

        if (!IsCameraLocked)
        {
            HandleMouseLook();
        }

        UpdateCameraForCrouch();
    }

    /// <summary>
    /// Late update processing for collision detection and camera positioning.
    /// Ensures camera adjustments occur after all other transformations are complete.
    /// Provides smooth and stable camera behavior in all camera modes.
    /// </summary>
    private void LateUpdate()
    {
        // Handle camera collision in LateUpdate for smooth results
        if (IsFirstPerson && cameraSettings.enableFirstPersonCollision)
        {
            HandleFirstPersonCollision();
        }
        else if (!IsFirstPerson)
        {
            HandleThirdPersonCollision();
        }
    }

    /// <summary>
    /// Comprehensive mouse look handling with vertical rotation clamping and sensitivity application.
    /// Separates vertical rotation (applied to pivot) from horizontal rotation (applied to player).
    /// Uses different clamp angles for first-person and third-person modes for optimal viewing experience.
    /// </summary>
    private void HandleMouseLook()
    {
        if (inputSystem == null) return;

        Vector2 mouseInput = inputSystem.GetMouseInput();

        float mouseX = mouseInput.x * cameraSettings.mouseSensitivity * Time.deltaTime;
        float mouseY = mouseInput.y * cameraSettings.mouseSensitivity * Time.deltaTime;

        // Vertical rotation (applied to camera pivot)
        xRotation -= mouseY;

        // Use different clamp angles based on camera mode for optimal experience
        float currentClampAngle = IsFirstPerson ?
            cameraSettings.firstPersonVerticalClamp :
            cameraSettings.thirdPersonVerticalClamp;

        xRotation = Mathf.Clamp(xRotation, -currentClampAngle, currentClampAngle);
        cameraPivot.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        // Horizontal rotation (applied to player transform)
        playerTransform.Rotate(Vector3.up * mouseX);
    }

    /// <summary>
    /// Advanced collision detection system for first-person camera using SphereCast.
    /// Prevents camera clipping through walls, objects, and NPCs for immersive experience.
    /// Maintains smooth transitions when approaching obstacles.
    /// </summary>
    private void HandleFirstPersonCollision()
    {
        if (IsCameraLocked) return;

        // Calcola la posizione desiderata della camera
        Vector3 desiredLocalPos = GetCurrentOffset();
        Vector3 desiredWorldPos = cameraPivot.TransformPoint(desiredLocalPos);

        // Direzione dalla pivot alla posizione desiderata
        Vector3 direction = (desiredWorldPos - cameraPivot.position).normalized;
        float distance = desiredLocalPos.magnitude;

        // Esegui SphereCast per rilevare collisioni
        if (Physics.SphereCast(cameraPivot.position,
                              cameraSettings.firstPersonCollisionRadius,
                              direction,
                              out RaycastHit hit,
                              distance,
                              cameraSettings.firstPersonCollisionMask))
        {
            // Evita collisioni con il player stesso
            if (hit.transform.IsChildOf(playerTransform) || hit.transform == playerTransform)
            {
                // Nessuna collisione rilevante, usa la posizione desiderata
                playerCamera.transform.localPosition = Vector3.Lerp(
                    playerCamera.transform.localPosition,
                    desiredLocalPos,
                    Time.deltaTime * cameraSettings.transitionSmoothness
                );
                return;
            }

            // Se colpiamo qualcosa, calcola la posizione sicura
            float safeDistance = Mathf.Max(hit.distance - cameraSettings.firstPersonCollisionOffset, 0.05f);
            Vector3 safeLocalPos = direction.normalized * safeDistance;

            // Applica la posizione sicura
            playerCamera.transform.localPosition = Vector3.Lerp(
                playerCamera.transform.localPosition,
                safeLocalPos,
                Time.deltaTime * cameraSettings.firstPersonCollisionSmoothness
            );

            // Debug visivo
            if (Debug.isDebugBuild)
            {
                Debug.DrawLine(cameraPivot.position, hit.point, Color.red);
                Debug.DrawRay(hit.point, hit.normal * 0.3f, Color.green);
            }
        }
        else
        {
            // Nessuna collisione, usa la posizione desiderata
            playerCamera.transform.localPosition = Vector3.Lerp(
                playerCamera.transform.localPosition,
                desiredLocalPos,
                Time.deltaTime * cameraSettings.transitionSmoothness
            );
        }
    }

    /// <summary>
    /// Advanced camera collision detection system for third-person mode using SphereCastAll.
    /// Prevents camera clipping through geometry while maintaining smooth movement.
    /// Implements collision offset for natural camera behavior and uses raycast for ground height verification.
    /// </summary>
    private void HandleThirdPersonCollision()
    {
        Vector3 desiredCamPos = cameraPivot.TransformPoint(currentTargetOffset);
        Vector3 direction = (desiredCamPos - cameraPivot.position).normalized;
        float distance = currentTargetOffset.magnitude;

        float closestDistance = distance;
        bool hasCollision = false;

        // Detect collisions using SphereCastAll to find all potential obstacles
        RaycastHit[] hits = Physics.SphereCastAll(cameraPivot.position,
                                                  cameraSettings.thirdPersonCollisionRadius,
                                                  direction,
                                                  distance,
                                                  cameraSettings.thirdPersonCollisionMask);

        foreach (RaycastHit hit in hits)
        {
            // Skip hits that are too close to the pivot or are part of the player
            if ((hit.distance > 0.1f) &&
                (hit.transform != playerTransform && !hit.transform.IsChildOf(playerTransform)) &&
                hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                hasCollision = true;
            }
        }

        Vector3 finalLocalPosition;

        if (hasCollision)
        {
            // Calculate safe distance with offset to prevent camera clipping
            float safeDistance = Mathf.Max(closestDistance - cameraSettings.thirdPersonCollisionOffset, 0.3f);
            finalLocalPosition = Vector3.forward * -safeDistance;
        }
        else
        {
            // No collision, use desired position
            finalLocalPosition = currentTargetOffset;
        }

        // CRITICAL: Apply minimum height constraint to prevent camera from going underground
        Vector3 worldPosition = cameraPivot.TransformPoint(finalLocalPosition);
        finalLocalPosition = ApplyMinimumHeightConstraint(worldPosition, finalLocalPosition);

        // Smooth transition to final position for polished camera movement
        playerCamera.transform.localPosition = Vector3.Lerp(
            playerCamera.transform.localPosition,
            finalLocalPosition,
            Time.deltaTime * 8f
        );
    }

    /// <summary>
    /// Height constraint system ensuring camera maintains minimum clearance above ground level.
    /// Uses downward raycasting to detect terrain and adjusts camera position to prevent underground viewing.
    /// Essential for maintaining playable camera angles in varied terrain environments.
    /// </summary>
    /// <param name="worldPosition">Proposed world position of the camera</param>
    /// <param name="localPosition">Current local position of the camera relative to pivot</param>
    /// <returns>Adjusted local position that respects minimum height constraint</returns>
    private Vector3 ApplyMinimumHeightConstraint(Vector3 worldPosition, Vector3 localPosition)
    {
        // Raycast downward to find ground height below camera position
        if (Physics.Raycast(worldPosition + Vector3.up * 2f, Vector3.down,
            out RaycastHit groundHit, 5f, cameraSettings.thirdPersonCollisionMask))
        {
            float heightAboveGround = worldPosition.y - groundHit.point.y;

            // If camera is too close to ground, raise it to maintain minimum height
            if (heightAboveGround < cameraSettings.minimumCameraHeight)
            {
                float requiredWorldY = groundHit.point.y + cameraSettings.minimumCameraHeight;
                float heightDifference = requiredWorldY - worldPosition.y;

                // Convert world height difference to local space for proper adjustment
                Vector3 localUp = cameraPivot.InverseTransformDirection(Vector3.up);
                Vector3 heightAdjustment = localUp * heightDifference;

                return localPosition + heightAdjustment;
            }
        }

        return localPosition;
    }

    /// <summary>
    /// Continuous monitoring of crouch state with automatic camera height adjustment.
    /// Only affects camera positioning in first-person mode for realistic perspective changes.
    /// Triggers smooth camera transitions when crouch state changes.
    /// </summary>
    private void UpdateCameraForCrouch()
    {
        if (movementSystem == null) return;

        Vector3 newTargetOffset = GetCurrentOffset();

        // Only update if target offset changed to avoid unnecessary processing
        if (newTargetOffset != currentTargetOffset)
        {
            currentTargetOffset = newTargetOffset;

            if (IsFirstPerson)
            {
                if (currentCameraMovement != null)
                    StopCoroutine(currentCameraMovement);

                currentCameraMovement = StartCoroutine(MoveCameraToOffset(currentTargetOffset));
            }
        }
    }

    /// <summary>
    /// Player model visibility management based on current camera mode.
    /// Hides player model in first-person for immersive experience and unobstructed view.
    /// Shows player model in third-person for contextual awareness and character presence.
    /// </summary>
    /// <param name="visible">Whether player model should be visible to the camera</param>
    private void TogglePlayerModelVisibility(bool visible)
    {
        // Handle standard Renderer components for simple meshes
        foreach (var renderer in playerTransform.GetComponentsInChildren<Renderer>())
        {
            renderer.enabled = visible;
        }

        // Handle SkinnedMeshRenderer components (typically for character models)
        foreach (var skinnedRenderer in playerTransform.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            skinnedRenderer.enabled = visible;
        }
    }

    /// <summary>
    /// Primary view mode toggling between first-person and third-person perspectives.
    /// Manages player model visibility, camera positioning, and system state updates.
    /// Provides smooth transitions and comprehensive mode-specific configuration.
    /// </summary>
    public void ToggleViewMode()
    {
        IsFirstPerson = !IsFirstPerson;

        // Hide player model in first-person for better immersion
        TogglePlayerModelVisibility(!IsFirstPerson);

        currentTargetOffset = GetCurrentOffset();

        // Smooth transition to new camera position
        if (currentCameraMovement != null)
            StopCoroutine(currentCameraMovement);

        currentCameraMovement = StartCoroutine(MoveCameraToOffset(currentTargetOffset));

        Debug.Log($"Camera mode: {(IsFirstPerson ? "First Person" : "Third Person")}");
    }

    /// <summary>
    /// Dynamic camera offset calculation based on current view mode and player state.
    /// Adjusts camera height for crouching in first-person for realistic perspective changes.
    /// Maintains consistent third-person offset while character animation handles crouch visualization.
    /// </summary>
    /// <returns>Vector3 representing the target camera position relative to pivot</returns>
    private Vector3 GetCurrentOffset()
    {
        bool isCrouching = movementSystem != null && movementSystem.IsCrouching;

        if (IsFirstPerson)
        {
            // Adjust camera height when crouching in first-person for realistic perspective
            return isCrouching ? cameraSettings.firstPersonCrouchOffset : cameraSettings.firstPersonOffset;
        }
        else
        {
            // Maintain consistent camera height in third-person (character model handles crouch animation)
            return cameraSettings.thirdPersonOffset;
        }
    }

    /// <summary>
    /// Smooth camera transition coroutine for polished position changes.
    /// Uses linear interpolation over time for natural camera movement between states.
    /// Ensures exact final positioning and proper coroutine cleanup.
    /// </summary>
    /// <param name="targetOffset">Destination position relative to camera pivot</param>
    /// <returns>IEnumerator for coroutine execution</returns>
    private IEnumerator MoveCameraToOffset(Vector3 targetOffset)
    {
        Vector3 startOffset = playerCamera.transform.localPosition;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime * cameraSettings.transitionSmoothness;
            playerCamera.transform.localPosition = Vector3.Lerp(startOffset, targetOffset, t);
            yield return null;
        }

        // Ensure exact final position for precision
        playerCamera.transform.localPosition = targetOffset;
        currentCameraMovement = null;
    }

    /// <summary>
    /// Cursor lock state toggling for switching between gameplay and UI interaction modes.
    /// Provides intuitive control over cursor behavior for different gameplay contexts.
    /// </summary>
    public void ToggleCursorLock()
    {
        // Do not allow cursor unlocking during dialogue
        if (isDialogueLocked)
        {
            Debug.Log("⚠️ Cannot toggle cursor during dialogue");
            return;
        }

        LockCursor(!IsCameraLocked);
    }

    /// <summary>
    /// Comprehensive cursor control system for locking and visibility management.
    /// Locked cursor provides superior mouse look experience for first-person gameplay.
    /// Unlocked cursor enables UI interaction and menu navigation.
    /// </summary>
    /// <param name="locked">Whether cursor should be locked to center and hidden</param>
    public void LockCursor(bool locked)
    {
        IsCameraLocked = !locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    /// <summary>
    /// Sets camera lock state specifically for dialogue sequences.
    /// Manages mouse input blocking and cursor state during narrative interactions.
    /// Preserves previous cursor state for seamless transition back to gameplay.
    /// </summary>
    /// <param name="locked">Whether camera should be locked for dialogue</param>
    public void SetCameraLockForDialogue(bool locked)
    {
        isDialogueLocked = locked;

        if (locked)
        {
            // Save current cursor state before locking for dialogue
            wasCursorLockedBeforeDialogue = (Cursor.lockState == CursorLockMode.Locked);

            // Force cursor unlock for dialogue interactions
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Debug.Log("📷 Camera locked for dialogue - mouse look disabled");
        }
        else
        {
            // Restore previous cursor state
            if (wasCursorLockedBeforeDialogue)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            Debug.Log("📷 Camera unlocked from dialogue - mouse look enabled");
        }
    }

    /// <summary>
    /// Comprehensive camera lock state management
    /// Provides external systems with current lock status for coordination
    /// </summary>
    public bool IsCameraDialogueLocked => isDialogueLocked;

    /// <summary>
    /// Emergency unlock method for system recovery
    /// Forces camera unlock regardless of current state
    /// Useful for game state transitions and error recovery
    /// </summary>
    public void ForceUnlockCamera()
    {
        isDialogueLocked = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Debug.Log("🔄 Camera forcefully unlocked");
    }

    /// <summary>
    /// Debug visualization for camera collision and height constraints in Scene view.
    /// Provides visual representation of camera behavior for development and debugging.
    /// Shows collision spheres, camera positions, and ground detection rays.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (cameraPivot == null) return;

        if (IsFirstPerson && cameraSettings.enableFirstPersonCollision)
        {
            // Draw first-person collision sphere
            Gizmos.color = Color.magenta;
            Vector3 desiredPos = cameraPivot.TransformPoint(GetCurrentOffset());
            Gizmos.DrawLine(cameraPivot.position, desiredPos);
            Gizmos.DrawWireSphere(cameraPivot.position, cameraSettings.firstPersonCollisionRadius);
            Gizmos.DrawWireSphere(desiredPos, cameraSettings.firstPersonCollisionRadius * 0.5f);
        }
        else if (!IsFirstPerson)
        {
            // Draw third-person collision sphere
            Gizmos.color = Color.cyan;
            Vector3 desiredPos = cameraPivot.TransformPoint(currentTargetOffset);
            Gizmos.DrawLine(cameraPivot.position, desiredPos);
            Gizmos.DrawWireSphere(desiredPos, cameraSettings.thirdPersonCollisionRadius);

            // Draw current camera position
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(playerCamera.transform.position,
                                 cameraSettings.thirdPersonCollisionRadius * 0.5f);

            // Draw minimum height debug visualization
            if (Physics.Raycast(playerCamera.transform.position + Vector3.up * 2f, Vector3.down,
                out RaycastHit groundHit, 5f, cameraSettings.thirdPersonCollisionMask))
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(playerCamera.transform.position, groundHit.point);
                Gizmos.DrawWireSphere(groundHit.point + Vector3.up * cameraSettings.minimumCameraHeight, 0.2f);
                Gizmos.color = Color.green;
                Gizmos.DrawLine(groundHit.point, groundHit.point + Vector3.up * cameraSettings.minimumCameraHeight);
            }
        }
    }
}