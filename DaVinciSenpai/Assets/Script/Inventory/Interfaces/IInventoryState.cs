// -----------------------------------------------------------------------------------------
// File: Script/Inventory/Interfaces/IInventoryState.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

public interface IInventoryState
{
    bool IsInventoryOpen { get; }
    void OpenInventory();
    void CloseInventory();
    void ToggleInventory();
}

public interface IItemContainer
{
    bool AddItem(InventoryItem item);
    bool RemoveItem(InventoryItem item);
    bool HasItem(int itemId);
    void Clear();
}