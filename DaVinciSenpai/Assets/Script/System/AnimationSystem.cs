// -----------------------------------------------------------------------------------------
// File: Script/Systems/AnimationSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Animation state management system that synchronizes character animations with gameplay states.
/// Bridges movement system state with animator parameters for responsive visual feedback.
/// Provides real-time animation updates based on character movement, stance, and physics.
/// Designed for flexibility with standard animation parameter naming conventions.
/// </summary>
public class AnimationSystem : MonoBehaviour
{
    [SerializeField] private MovementSystem movementSystem;
    [SerializeField] private Animator animator;

    /// <summary>
    /// Continuous update loop that synchronizes animation parameters with current state
    /// Translates movement system state into animator parameter values
    /// Ensures smooth and responsive animation transitions
    /// </summary>
    private void Update()
    {
        if (animator == null || movementSystem == null) return;

        UpdateMovementAnimations();
    }

    /// <summary>
    /// Comprehensive animation parameter update method
    /// Maps movement system boolean states to corresponding animator parameters
    /// Supports complex animation blends through multiple parameter coordination
    /// Note: Interaction triggers are managed separately by InteractionSystem
    /// </summary>
    private void UpdateMovementAnimations()
    {
        animator.SetBool("isWalking", movementSystem.IsMoving);
        animator.SetBool("isRunning", movementSystem.IsRunning);
        animator.SetBool("isCrouching", movementSystem.IsCrouching);
        animator.SetBool("isJumping", movementSystem.IsJumping);
        animator.SetBool("isGrounded", movementSystem.IsGrounded);

        // Note: "Interact" and "Pickup" triggers are handled by InteractionSystem
    }
}