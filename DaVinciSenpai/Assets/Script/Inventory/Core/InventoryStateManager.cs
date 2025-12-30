// -----------------------------------------------------------------------------------------
// File: Script/Inventory/Core/InventoryStateManager.cs  
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Singleton manager for tracking and controlling the global inventory open/close state.
/// Provides centralized access to inventory state for UI systems, input handlers, and other subsystems.
/// </summary>
public class InventoryStateManager : MonoBehaviour
{
    /// <summary>
    /// Gets the singleton instance of the InventoryStateManager.
    /// </summary>
    public static InventoryStateManager Instance { get; private set; }

    /// <summary>
    /// Gets whether the inventory UI is currently open and visible to the player.
    /// </summary>
    public bool IsInventoryOpen { get; private set; }

    /// <summary>
    /// Initializes the singleton instance and ensures persistent existence across scene loads.
    /// Implements duplicate prevention for robust singleton pattern.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Opens the inventory system and updates the global state.
    /// Should be called by UI systems when the inventory interface becomes visible.
    /// </summary>
    public void OpenInventory()
    {
        IsInventoryOpen = true;
        Debug.Log("📦 Inventory opened");
    }

    /// <summary>
    /// Closes the inventory system and updates the global state.
    /// Should be called by UI systems when the inventory interface is hidden.
    /// </summary>
    public void CloseInventory()
    {
        IsInventoryOpen = false;
        Debug.Log("📦 Inventory closed");
    }

    /// <summary>
    /// Toggles the inventory open/closed state.
    /// Useful for keyboard shortcuts and controller input handling.
    /// </summary>
    public void ToggleInventory()
    {
        IsInventoryOpen = !IsInventoryOpen;
        Debug.Log($"📦 Inventory toggled: {IsInventoryOpen}");
    }
}