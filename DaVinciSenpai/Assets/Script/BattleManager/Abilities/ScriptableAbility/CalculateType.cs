// -----------------------------------------------------------------------------------------
// File: Script/Abilities/ScriptableAbility/CalculateType.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using UnityEngine;

[System.Serializable]
/// <summary>
/// Defines how a modifier value is applied to a base stat or damage calculation.
/// Determines the mathematical operation used in combat formulas.
/// </summary>
public enum CalculateType
{
    /// <summary>
    /// Add or subtract a flat value from the base (e.g., +10 Attack, -5 Defense).
    /// </summary>
    [InspectorName("Sum (+|-)")]
    Sum,
    /// <summary>
    /// Multiply the base value by a factor (e.g., 1.5x Damage, 0.75x Resistance).
    /// </summary>
    [InspectorName("Mux (*)")]
    Mux,

    /// <summary>
    /// Apply a percentage-based adjustment to the final value (e.g., +50% Critical Chance).
    /// </summary>
    [InspectorName("Perc (%)")]
    Percent
}