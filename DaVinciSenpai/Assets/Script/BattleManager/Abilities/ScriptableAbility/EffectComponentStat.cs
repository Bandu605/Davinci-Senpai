// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/EffectComponentStat.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using System;
using UnityEngine;

/// <summary>
/// Represents a single stat modification component within an effect.
/// Defines which attribute is modified, the value of modification, and calculation method.
/// Implements ICloneable for runtime duplication.
/// </summary>
[System.Serializable]
public class EffectComponentStat : ICloneable
{
    /// <summary>
    /// Type of attribute being modified (HP, Strength, Magic, etc.)
    /// </summary>
    public AttributeType AttributeType;

    /// <summary>
    /// Numerical value of the stat modification
    /// </summary>
    public float Value;

    /// <summary>
    /// Calculation method for applying the value (additive, multiplicative, etc.)
    /// </summary>
    public CalculateType CalculateType;

    /// <summary>
    /// Initializes a new stat effect component with specified parameters.
    /// </summary>
    /// <param name="AttributeType">Type of attribute to modify</param>
    /// <param name="Value">Modification value</param>
    /// <param name="CalculateType">Calculation method for applying the value</param>
    public EffectComponentStat(AttributeType AttributeType, float Value, CalculateType CalculateType)
    {
        this.AttributeType = AttributeType;
        this.Value = Value;
        this.CalculateType = CalculateType;
    }

    /// <summary>
    /// Creates a shallow clone of the EffectComponentStat.
    /// </summary>
    /// <returns>New instance with copied property values</returns>
    public object Clone()
    {
        return new EffectComponentStat(this.AttributeType, this.Value, this.CalculateType);
    }
}