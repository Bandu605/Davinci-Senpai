// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Fighters
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

/// <summary>
/// A struct to hold the detailed results of a damage calculation.
/// Used to break down the final outcome of an attack for precise feedback and effects.
/// </summary>
public struct DamageResult
{
    /// <summary>
    /// The fighter's HP value after the damage is applied.
    /// </summary>
    public float NewHp;
    /// <summary>
    /// The amount of damage that was negated or absorbed (e.g., by shields or armor).
    /// </summary>
    public float DamageAbsorbed;

    /// <summary>
    /// The actual amount of damage that was subtracted from the HP.
    /// </summary>
    public float DamageToHp;
}