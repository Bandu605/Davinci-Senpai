// -----------------------------------------------------------------------------------------
// File: Script/Animation/ChestAnimationStateController.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Animation controller specialized for chest objects, managing open/close states and transitions.
/// Provides clean interface between interaction system and animation system with state validation.
/// Handles animation triggering, state tracking, and prevents animation conflicts through internal flags.
/// Designed for reliability and easy integration with various chest prefab structures.
/// </summary>
public class ChestAnimationStateController : MonoBehaviour
{
    /// <summary>
    /// Cached reference to the Animator component controlling chest visuals
    /// Searched in children to accommodate various chest prefab hierarchies
    /// </summary>
    Animator chestAnimator;

    /// <summary>
    /// Internal state flag preventing multiple opening attempts and animation conflicts
    /// Ensures chest can only be opened once per gameplay session
    /// </summary>
    private bool isOpened = false;

    /// <summary>
    /// Initializes animation system by locating Animator component in chest hierarchy
    /// Searches both direct children and specific child objects for maximum compatibility
    /// Provides error logging if essential components are missing
    /// </summary>
    void Start()
    {
        // Search for Animator in children for flexible prefab structures
        chestAnimator = GetComponentInChildren<Animator>();

        // Fallback search for specific chest lid structure
        if (chestAnimator == null)
        {
            Transform lid = transform.Find("Lid");
            if (lid != null)
                chestAnimator = lid.GetComponent<Animator>();
        }

        if (chestAnimator == null)
        {
            Debug.LogError("Animator component not found on chest or its children!");
        }
    }

    /// <summary>
    /// Public interface method for triggering chest opening sequence
    /// Validates state conditions, triggers animation, and updates internal flags
    /// Called by ChestInteractable during player interaction
    /// </summary>
    public void TriggerOpenAnimation()
    {
        // Early exit if essential components are missing
        if (chestAnimator == null) return;

        // State validation to prevent multiple triggers
        if (isOpened)
        {
            Debug.LogWarning("Chest already opened, ignoring interaction.");
            return;
        }

        // 1. Activate the "Open" Trigger parameter in the Animator
        chestAnimator.SetTrigger("Open");

        // 2. Update internal state to prevent re-opening
        isOpened = true;
        Debug.Log("Chest Open Animation Triggered.");

        // Extension point for loot distribution or delayed closing logic
    }
}