// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Stats/Stat.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Represents the statistical attributes of a fighter at a specific experience level.
/// Serializable class that can be inspected and modified in the Unity Editor.
/// </summary>
public class Stat
{
    // ===== PUBLIC PROPERTIES =====
    /// <summary>Experience level associated with these stats.</summary>
    [SerializeField] public int Level { get; set; }

    /// <summary>Maximum hit points at this level.</summary>
    [SerializeField] public float Hp { get; set; }

    /// <summary>Maximum mana points at this level.</summary>
    [SerializeField] public float Mana { get; set; }

    /// <summary>Agility/speed stat at this level.</summary>
    [SerializeField] public float Agility { get; set; }

    /// <summary>Physical strength stat at this level.</summary>
    [SerializeField] public float Strength { get; set; }

    /// <summary>Magical power stat at this level.</summary>
    [SerializeField] public float Magic { get; set; }

    /// <summary>Accuracy/hit chance stat at this level.</summary>
    [SerializeField] public float Accuracy { get; set; }
}