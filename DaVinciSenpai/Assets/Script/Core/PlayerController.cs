// -----------------------------------------------------------------------------------------
// File: Script/Core/PlayerController.cs
// Version: 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Central coordination system that initializes and validates all player-related subsystems.
/// Ensures proper component setup, dependency resolution, and system integration during startup.
/// Provides single point of control for player entity initialization and error handling.
/// Critical for maintaining system integrity and preventing runtime component failures.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("System References")]
    [Tooltip("Reference to the InputSystem component handling player input processing")]
    [SerializeField] private InputSystem inputSystem;

    [Tooltip("Reference to the MovementSystem component responsible for character locomotion")]
    [SerializeField] private MovementSystem movementSystem;

    [Tooltip("Reference to the InteractionSystem component managing player-world interactions")]
    [SerializeField] private InteractionSystem interactionSystem;

    [Tooltip("Reference to the AnimationSystem component controlling character animations")]
    [SerializeField] private AnimationSystem animationSystem;

    [Tooltip("Reference to the InteractionAura component detecting interactable objects")]
    [SerializeField] private InteractionAura interactionAura;

    [Tooltip("Reference to the CameraSystem component managing player camera behavior")]
    [SerializeField] private CameraSystem cameraSystem;

    /// <summary>
    /// Gets whether the player character is currently in crouching state.
    /// </summary>
    /// <value>True if player is crouching; otherwise false.</value>
    public bool IsCrouching { get; private set; }

    /// <summary>
    /// Initialization method called when script instance is being loaded.
    /// Coordinates component setup and validation in correct order.
    /// </summary>
    private void Awake()
    {
        EnsureComponents();
        ValidateDependencies();
    }

    /// <summary>
    /// Component resolution system that ensures all required systems are present.
    /// Uses GetComponent with fallback to AddComponent for automatic setup.
    /// Handles both existing components and missing component scenarios.
    /// </summary>
    /// <remarks>
    /// The method attempts to find existing components first, then adds missing ones.
    /// This provides flexibility during both development and runtime.
    /// </remarks>
    private void EnsureComponents()
    {
        // Resolve or create all core system components
        movementSystem = GetComponent<MovementSystem>() ?? gameObject.AddComponent<MovementSystem>();
        interactionSystem = GetComponent<InteractionSystem>() ?? gameObject.AddComponent<InteractionSystem>();
        animationSystem = GetComponent<AnimationSystem>() ?? gameObject.AddComponent<AnimationSystem>();
        cameraSystem = GetComponent<CameraSystem>() ?? gameObject.AddComponent<CameraSystem>();

        // InteractionAura is typically on a child object
        interactionAura = GetComponentInChildren<InteractionAura>();
    }

    /// <summary>
    /// Dependency validation system that checks for critical component presence.
    /// Provides clear error messages for missing essential components.
    /// Helps identify setup issues during development before they cause runtime errors.
    /// </summary>
    /// <remarks>
    /// Validates both direct component references and scene dependencies like Main Camera.
    /// Each missing component generates a specific error message for easier debugging.
    /// </remarks>
    private void ValidateDependencies()
    {
        if (interactionAura == null)
            Debug.LogError("InteractionAura not found in children!");

        if (GetComponent<Animator>() == null)
            Debug.LogError("Animator component missing!");

        if (GetComponent<CharacterController>() == null)
            Debug.LogError("CharacterController component missing!");

        if (Camera.main == null)
            Debug.LogError("Main Camera not found in scene!");
    }

    /// <summary>
    /// Frame update method that processes player input for crouch state toggling.
    /// Monitors C key press to toggle crouching state and updates the IsCrouching property.
    /// </summary>
    /// <remarks>
    /// This provides a simple debug/development crouch toggle. In production,
    /// crouch logic should be integrated with the MovementSystem for proper physics handling.
    /// </remarks>
    private void Update()
    {
        // Toggle crouch state when C key is pressed
        if (Input.GetKeyDown(KeyCode.C))
        {
            IsCrouching = !IsCrouching;
            Debug.Log($"Crouch: {IsCrouching}");
        }
    }
}