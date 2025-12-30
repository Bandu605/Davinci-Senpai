// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/AttributeType.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Enumeration defining all attribute types used in abilities and effects.
/// Represents the core character statistics that can be modified by game mechanics.
/// </summary>
[System.Serializable]
public enum AttributeType
{
    /// <summary>
    /// Health Points - represents character's current health/life force
    /// </summary>
    Hp,

    /// <summary>
    /// Agility - affects movement speed, evasion, and turn order
    /// </summary>
    Agility,

    /// <summary>
    /// Strength - affects physical attack damage
    /// </summary>
    Strength,

    /// <summary>
    /// Magic - affects spell power and magical defenses
    /// </summary>
    Magic,

    /// <summary>
    /// Accuracy - affects hit chance for attacks and abilities
    /// </summary>
    Accuracy
}