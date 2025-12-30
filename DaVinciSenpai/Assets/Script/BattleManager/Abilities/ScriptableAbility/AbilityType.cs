// -----------------------------------------------------------------------------------------
// File: Script/Abilities/ScriptableAbility/AbilityType.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

[System.Serializable]
/// <summary>
/// Defines the primary category or role of an ability.
/// Used to classify abilities for UI filtering, balancing, and strategic purposes.
/// </summary>
public enum AbilityType
{
    /// <summary>
    /// Offensive abilities focused on dealing damage or applying harmful effects.
    /// </summary>
    Attack,
    /// <summary>
    /// Defensive or supportive abilities focused on healing, protection, or buffs.
    /// </summary>
    Defence,

    /// <summary>
    /// Utility or situational abilities that don't fit cleanly into Attack or Defence categories.
    /// </summary>
    Special
}