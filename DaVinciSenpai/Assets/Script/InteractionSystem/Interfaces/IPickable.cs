// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Interfaces/IPickable.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
/// <summary>
/// Specialized interface for objects that can be picked up and added to inventory.
/// Extends IInteractable with item-specific properties required for inventory management.
/// Used by BasePickable and inventory system to handle item collection and storage.
/// </summary>
public interface IPickable : IInteractable
{
    /// <summary>
    /// Unique identifier name for the item
    /// </summary>
    string ItemName { get; }

    /// <summary>
    /// Numerical ID used for item recognition and stacking
    /// </summary>
    int ItemID { get; }
}