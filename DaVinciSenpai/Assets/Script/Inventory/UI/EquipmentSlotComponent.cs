// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/EquipmentSlotComponent.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// UI component representing a single equipment slot for a character in the inventory/equipment screen.
/// Displays equipped item icons and manages visual state for empty/filled equipment slots.
/// Integrates with CharacterSlot and EquipmentSlot enums for proper slot identification.
/// </summary>
public class EquipmentSlotComponent : MonoBehaviour
{
    [Header("Slot Configuration")]
    /// <summary>
    /// The type of equipment this slot represents (Weapon, Armor, Shield).
    /// </summary>
    public EquipmentSlot slotType;

    [FormerlySerializedAs("CharacterSlots")]
    [FormerlySerializedAs("characterSlot")]
    /// <summary>
    /// The character this slot belongs to.
    /// </summary>
    public CharacterSlot characterSlot;

    [Header("UI References")]
    /// <summary>
    /// Image component for displaying the equipped item's icon.
    /// </summary>
    public Image icon;

    /// <summary>
    /// Text component for displaying the slot name.
    /// </summary>
    public Text slotName;

    /// <summary>
    /// GameObject that indicates when the slot is empty (e.g., a placeholder icon).
    /// </summary>
    public GameObject emptyIndicator;

    /// <summary>
    /// The currently equipped item in this slot, or null if empty.
    /// </summary>
    private InventoryItem equippedItem;

    /// <summary>
    /// Initializes the equipment slot with specific character and equipment slot types.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot this equipment slot belongs to.</param>
    /// <param name="slot">The EquipmentSlot type this represents.</param>
    public void Setup(CharacterSlot characterSlot, EquipmentSlot slot)
    {
        this.characterSlot = characterSlot;
        slotType = slot;

        if (slotName != null)
            slotName.text = slot.ToString();
    }

    /// <summary>
    /// Equips an item to this slot and updates the UI accordingly.
    /// </summary>
    /// <param name="item">The InventoryItem to equip.</param>
    public void EquipItem(InventoryItem item)
    {
        equippedItem = item;

        if (icon != null && item.itemIcon != null)
        {
            icon.sprite = item.itemIcon;
            icon.color = Color.white;
        }

        if (emptyIndicator != null)
            emptyIndicator.SetActive(false);
    }

    /// <summary>
    /// Unequips the current item from this slot and resets the UI to empty state.
    /// </summary>
    public void UnequipItem()
    {
        equippedItem = null;

        if (icon != null)
        {
            icon.sprite = null;
            icon.color = new Color(1, 1, 1, 0.3f);
        }

        if (emptyIndicator != null)
            emptyIndicator.SetActive(true);
    }
}