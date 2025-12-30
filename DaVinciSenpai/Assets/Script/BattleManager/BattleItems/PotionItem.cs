// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleItems/PotionItem.cs
// Version: beta 1.1.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using BattleSystem;
using System.Text;

/// <summary>
/// Battle consumable component (Food/Potion) used by the battle UI.
/// Contains icon/name and stat modifiers, and can apply its effect to an IFighter target.
/// 
/// IMPORTANT:
/// - To allow correct consumption from PlayerInventory, this item should expose itemID (InventoryItem.itemID).
/// - If you already have itemID on another component (SimplePickable/BasePickable), BattleItemManager can find it.
/// - Otherwise, enable the itemID field below and assign it on each potion prefab.
/// </summary>
public class PotionItem : MonoBehaviour
{
    // ============================
    // IDENTITY FIELDS
    // ============================

    [Header("Identity (recommended)")]
    [Tooltip("Must match InventoryItem.itemID so the system can remove the correct item from PlayerInventory.")]
    public int itemID; // ✅ recommended (set on prefab)

    // ============================
    // UI FIELDS
    // ============================

    [Header("UI")]
    public Sprite itemIcon; // Icon displayed in UI
    public string itemName; // Display name of the item

    // ============================
    // STAT MODIFIER FIELDS
    // ============================

    [Header("Modifiers")]
    public float hpModifier;    // Health points modification
    public float agiModifier;   // Agility stat modification
    public float strModifier;   // Strength stat modification
    public float magModifier;   // Magic stat modification
    public float accModifier;   // Accuracy stat modification

    // ============================
    // PUBLIC METHODS
    // ============================

    /// <summary>
    /// Applies the potion effect to a target fighter.
    /// Original logic preserved for healing, damage, and stat modifications.
    /// </summary>
    /// <param name="target">The fighter receiving the consumable effect</param>
    public void ApplyEffect(IFighter target)
    {
        if (target == null) return;

        StringBuilder logMessage = new StringBuilder();
        logMessage.Append($"<color=green>[ITEM USED]</color> {target.fighterName} used <b>{itemName}</b>. ");

        // Apply HP modification (healing or damage)
        if (hpModifier != 0)
        {
            float oldHp = target.currentHp;
            if (hpModifier > 0)
            {
                target.Heal(hpModifier);
                logMessage.Append($"HP: {oldHp:F0} + {hpModifier:F0} -> {target.currentHp:F0}. ");
            }
            else
            {
                target.TakeDamage(Mathf.Abs(hpModifier));
                logMessage.Append($"HP: {oldHp:F0} - {Mathf.Abs(hpModifier):F0} -> {target.currentHp:F0}. ");
            }
        }

        // Apply Agility modification with cap check
        if (agiModifier != 0)
        {
            float oldStat = target.currentAgility;
            target.currentAgility += agiModifier;
            if (target.OriginatingData != null && target.currentAgility > target.OriginatingData.TotalStats.agility)
            {
                target.currentAgility = target.OriginatingData.TotalStats.agility;
            }
            logMessage.Append($"AGI: {oldStat:F0} + {agiModifier:F0} -> {target.currentAgility:F0}. ");
        }

        // Apply Strength modification with cap check
        if (strModifier != 0)
        {
            float oldStat = target.currentStrength;
            target.currentStrength += strModifier;
            if (target.OriginatingData != null && target.currentStrength > target.OriginatingData.TotalStats.strength)
            {
                target.currentStrength = target.OriginatingData.TotalStats.strength;
            }
            logMessage.Append($"STR: {oldStat:F0} + {strModifier:F0} -> {target.currentStrength:F0}. ");
        }

        // Apply Magic modification with cap check
        if (magModifier != 0)
        {
            float oldStat = target.currentMagic;
            target.currentMagic += magModifier;
            if (target.OriginatingData != null && target.currentMagic > target.OriginatingData.TotalStats.magic)
            {
                target.currentMagic = target.OriginatingData.TotalStats.magic;
            }
            logMessage.Append($"MAG: {oldStat:F0} + {magModifier:F0} -> {target.currentMagic:F0}. ");
        }

        // Apply Accuracy modification with cap check
        if (accModifier != 0)
        {
            float oldStat = target.currentAccuracy;
            target.currentAccuracy += accModifier;
            if (target.OriginatingData != null && target.currentAccuracy > target.OriginatingData.TotalStats.accuracy)
            {
                target.currentAccuracy = target.OriginatingData.TotalStats.accuracy;
            }
            logMessage.Append($"ACC: {oldStat:F0} + {accModifier:F0} -> {target.currentAccuracy:F0}. ");
        }

        Debug.Log(logMessage.ToString());
    }
}