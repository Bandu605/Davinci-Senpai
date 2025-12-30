// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Implementations/GenericInteractable.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Flexible interactable implementation using UnityEvent system for designer-friendly interaction setup.
/// Allows non-programmers to configure complex interaction behaviors directly in the inspector
/// without writing code. Ideal for simple interactions like activating mechanisms, toggling objects,
/// or triggering scene events. Maintains all base interactable functionality while adding event flexibility.
/// </summary>
public class GenericInteractable : BaseInteractable
{
    [Header("Interaction Events")]
    public UnityEvent OnInteract;

    /// <summary>
    /// Executes configured UnityEvent when interacted with, providing maximum design flexibility
    /// Invokes all connected events in the inspector and logs interaction for debugging
    /// </summary>
    public override void Interact()
    {
        OnInteract?.Invoke();
        Debug.Log($"Interacted with: {InteractionText}");
    }
}