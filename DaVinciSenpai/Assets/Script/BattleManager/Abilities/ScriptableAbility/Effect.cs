// -----------------------------------------------------------------------------------------
// File: Script/Abilities/ScriptableAbility/Effect.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using System;
using UnityEngine;
using FullOpaqueVFX;

/// <summary>
/// Represents a single logical effect within an ability, defining its battle behavior, targeting rules,
/// duration, and visual presentation. Implements ICloneable for runtime duplication.
/// </summary>
[System.Serializable]
public class Effect : ICloneable
{
    // ===== BATTLE LOGIC =====
    [Header("Battle Logic")]
    /// <summary>
    /// The type/category of this effect (e.g., Damage, Heal, Buff, Debuff).
    /// </summary>
    public EffectType effectType;

    /// <summary>
    /// The stat component defining the effect's magnitude, scaling, and formula.
    /// </summary>
    public EffectComponentStat EffectComponentStat;

    [Tooltip("Bonus Accuracy for this specific move. Added to Character's Accuracy.")]
    /// <summary>
    /// Bonus Accuracy for this specific effect. Added to the caster's base Accuracy.
    /// </summary>
    public float moveAccuracy; // --- NEW: Move's Accuracy ---

    [InspectorName("Turns Lasting")]
    /// <summary>
    /// Number of battle turns this effect lasts (0 for instant effects).
    /// </summary>
    public int durationTurns;

    [InspectorName("# of targets")]
    /// <summary>
    /// Maximum number of targets this effect can be applied to.
    /// </summary>
    public int numberOfTargets;

    [InspectorName("Hit random")]
    [SerializeField]
    /// <summary>
    /// If true, targets are selected randomly from valid candidates.
    /// </summary>
    public bool randomTarget;

    // ===== VISUALS =====

    [Header("Visuals")]
    [Tooltip("The visual spell effect to play when this logical effect is applied.")]
    /// <summary>
    /// The visual effect (VFX) data to play when this logical effect is applied.
    /// </summary>
    public SpellData spellVFX;

    // ===== CLONING =====

    /// <summary>
    /// Creates a deep copy of this Effect instance.
    /// </summary>
    /// <returns>A new Effect instance with cloned values.</returns>
    public object Clone()
    {
        return new Effect(
            this.effectType,
            (EffectComponentStat)this.EffectComponentStat.Clone(),
            this.moveAccuracy, // Pass the new field
            this.durationTurns,
            this.numberOfTargets,
            this.randomTarget,
            this.spellVFX
        );
    }

    /// <summary>
    /// Constructs a new Effect with specified parameters.
    /// </summary>
    /// <param name="effectType">The type/category of the effect.</param>
    /// <param name="effectComponentStat">The stat component defining magnitude and scaling.</param>
    /// <param name="moveAccuracy">Bonus accuracy added to the caster's base accuracy.</param>
    /// <param name="durationTurns">Number of turns the effect lasts.</param>
    /// <param name="numberOfTargets">Maximum number of targets.</param>
    /// <param name="randomTarget">Whether targets are selected randomly.</param>
    /// <param name="vfx">The visual effect data to play.</param>
    public Effect(EffectType effectType, EffectComponentStat effectComponentStat, float moveAccuracy, int durationTurns, int numberOfTargets, bool randomTarget, SpellData vfx)
    {
        this.effectType = effectType;
        this.EffectComponentStat = effectComponentStat;
        this.moveAccuracy = moveAccuracy;
        this.durationTurns = durationTurns;
        this.numberOfTargets = numberOfTargets;
        this.randomTarget = randomTarget;
        this.spellVFX = vfx;
    }
}