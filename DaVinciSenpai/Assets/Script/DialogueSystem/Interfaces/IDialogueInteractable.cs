// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Interfaces/IDialogueInteractable.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Interface defining contract for game objects that support dialogue interactions.
/// Provides standardized methods for initiating, terminating, and querying dialogue interactions.
/// Implemented by NPCs, interactive objects, and environmental triggers that engage in dialogue.
/// </summary>
/// <remarks>
/// This interface enables polymorphic dialogue handling across different interaction types.
/// DialogueManager uses this interface to uniformly handle dialogue initiation from various sources.
/// </remarks>
public interface IDialogueInteractable
{
    /// <summary>
    /// Initiates dialogue interaction with this object.
    /// Called when player interacts with the object while dialogue is available.
    /// </summary>
    /// <remarks>
    /// Implementation should:
    /// - Load appropriate DialogueTree
    /// - Call DialogueManager.StartDialogue()
    /// - Handle any pre-dialogue setup (animations, positioning, etc.)
    /// - Manage dialogue state for the object
    /// </remarks>
    void StartDialogue();

    /// <summary>
    /// Terminates ongoing dialogue interaction with this object.
    /// Called when dialogue ends either naturally or is forcibly terminated.
    /// </summary>
    /// <remarks>
    /// Implementation should:
    /// - Clean up any dialogue-specific states
    /// - Reset interaction readiness if applicable
    /// - Handle post-dialogue cleanup (animations, UI, etc.)
    /// - Trigger any post-dialogue events or callbacks
    /// </remarks>
    void EndDialogue();

    /// <summary>
    /// Determines whether this object is currently available for dialogue interaction.
    /// </summary>
    /// <returns>True if object can be interacted with for dialogue, false otherwise.</returns>
    /// <remarks>
    /// Useful for:
    /// - Conditional dialogue availability (quests, time of day, flags)
    /// - Cooldown periods between interactions
    /// - State-based interaction locking (e.g., during combat)
    /// - UI feedback (greying out interaction prompts)
    /// </remarks>
    bool CanInteract();

    /// <summary>
    /// Retrieves context-sensitive interaction text for display to the player.
    /// </summary>
    /// <returns>Localized or contextual string describing the available interaction.</returns>
    /// <remarks>
    /// Examples:
    /// - "Talk to Leonardo"
    /// - "Examine mysterious painting"
    /// - "Listen to ghostly whispers"
    /// Should adapt based on game state, previous interactions, or object conditions.
    /// </remarks>
    string GetInteractionText();
}