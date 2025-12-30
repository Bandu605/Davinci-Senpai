// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Fighters/IFighter.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;
using BattleSystem;

/// <summary>
/// Defines the core interface for all fighters in the battle system.
/// Contains properties and methods for fighter state, attributes, abilities, and combat effects.
/// </summary>
public interface IFighter
{
    // ===== BASIC PROPERTIES =====
    /// <summary>Display name of the fighter.</summary>
    string fighterName { get; }

    /// <summary>Original character data defining the fighter's base stats.</summary>
    CharacterData OriginatingData { get; }

    /// <summary>List of abilities available to this fighter.</summary>
    List<IAbility> abilities { get; set; }

    /// <summary>Counter tracking special ability usage.</summary>
    int specialUsed { get; set; }

    /// <summary>Current level of the fighter.</summary>
    int currentLevel { get; set; }

    // ===== COMBAT STATE FLAGS =====

    /// <summary>Currently active stance effect.</summary>
    EffectInstance ActiveStance { get; set; }

    /// <summary>Flag indicating if the fighter should skip their next turn.</summary>
    bool SkipNextTurn { get; set; }

    /// <summary>Currently active counter attack effect.</summary>
    EffectInstance ActiveCounter { get; set; }

    /// <summary>Currently active protection effect.</summary>
    EffectInstance ActiveProtection { get; set; }

    /// <summary>Flag indicating if Absolute Form ability is ready.</summary>
    bool IsAbsoluteFormReady { get; set; }

    /// <summary>Flag indicating if Servant Sacrifice effect is active.</summary>
    bool IsServantSacrificeActive { get; set; }

    // ===== CURRENT ATTRIBUTES =====

    /// <summary>Current hit points.</summary>
    float currentHp { get; set; }

    /// <summary>Current agility stat value.</summary>
    float currentAgility { get; set; }

    /// <summary>Current strength stat value.</summary>
    float currentStrength { get; set; }

    /// <summary>Current magic stat value.</summary>
    float currentMagic { get; set; }

    /// <summary>Current accuracy stat value.</summary>
    float currentAccuracy { get; set; }

    // ===== COMBAT METHODS =====

    /// <summary>
    /// Increments the special ability usage counter.
    /// </summary>
    void IncrementSpecialCounter();

    /// <summary>
    /// Checks if the fighter is dead (HP ≤ 0).
    /// </summary>
    /// <returns>True if fighter is dead, false otherwise.</returns>
    bool IsDead();

    /// <summary>
    /// Gets the current value of a specific attribute.
    /// </summary>
    /// <param name="attributeType">Type of attribute to retrieve.</param>
    /// <returns>Current value of the requested attribute.</returns>
    float getAttribute(AttributeType attributeType);

    /// <summary>
    /// Applies damage to the fighter and returns the result.
    /// </summary>
    /// <param name="damageAmount">Amount of damage to apply.</param>
    /// <returns>DamageResult containing details about the damage calculation.</returns>
    DamageResult TakeDamage(float damageAmount);

    /// <summary>
    /// Heals the fighter by specified amount.
    /// </summary>
    /// <param name="healAmount">Amount of healing to apply.</param>
    void Heal(float healAmount);

    /// <summary>
    /// Applies a temporary buff to a specific attribute.
    /// </summary>
    /// <param name="attribute">Type of attribute to buff.</param>
    /// <param name="value">Amount to increase the attribute by.</param>
    void ApplyBuff(AttributeType attribute, float value);

    /// <summary>
    /// Resets all temporary buffs to their base values.
    /// </summary>
    void ResetBuffers();
}