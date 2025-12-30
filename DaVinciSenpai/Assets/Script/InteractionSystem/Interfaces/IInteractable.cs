// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Interfaces/IInteractable.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
/// <summary>
/// Core interface defining the contract for all interactable objects in the system.
/// Provides standardized methods for interaction visualization and execution.
/// Implemented by BaseInteractable and all derived classes to ensure consistent
/// interaction behavior across different object types.
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Display text shown when the object is interactable
    /// </summary>
    string InteractionText { get; }

    /// <summary>
    /// Shows interaction UI elements (prompts, indicators, etc.)
    /// </summary>
    void ShowUI();

    /// <summary>
    /// Hides interaction UI elements when no longer relevant
    /// </summary>
    void HideUI();

    /// <summary>
    /// Executes the primary interaction logic for this object
    /// </summary>
    void Interact();

   
}