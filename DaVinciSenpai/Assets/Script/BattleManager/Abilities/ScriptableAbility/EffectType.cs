// -----------------------------------------------------------------------------------------
// File: Script/Abilities/ScriptableAbility/EffectType.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

[System.Serializable]
/// <summary>
/// Defines the specific type of effect an ability can apply in battle.
/// Used to categorize and trigger different visual/audio feedback, animations, and logic handlers.
/// </summary>
public enum EffectType
{
    /// <summary>
    /// Physical damage calculation (uses Attack vs. Defense stats).
    /// </summary>
    [InspectorName("Phisical Damage")]
    Phisical_Damage,
    /// <summary>
    /// Magical damage calculation (uses Magic vs. Magic Resistance stats).
    /// </summary>
    [InspectorName("Magical Damage")]
    Magical_Damage,

    /// <summary>
    /// Healing applied to the caster.
    /// </summary>
    [InspectorName("Heal Self")]
    Heal_Self,

    /// <summary>
    /// Healing applied to a single ally.
    /// </summary>
    [InspectorName("Heal Ally")]
    Heal_Ally,

    /// <summary>
    /// Positive status effect applied to the caster.
    /// </summary>
    [InspectorName("Buff Self")]
    Buff_Self,

    /// <summary>
    /// Positive status effect applied to a single ally.
    /// </summary>
    [InspectorName("Buff Ally")]
    Buff_Ally,

    /// <summary>
    /// Positive status effect applied to all party members.
    /// </summary>
    [InspectorName("Buff All Party")]
    Buff_All_Party,

    /// <summary>
    /// Negative status effect applied to a single enemy.
    /// </summary>
    [InspectorName("Debuff Enemy")]
    Debuff_Enemy,

    /// <summary>
    /// Negative status effect applied to all enemies.
    /// </summary>
    [InspectorName("Debuff All Enemies")]
    Debuff_All_Enemies,

    /// <summary>
    /// Damage mitigation or damage-blocking effect.
    /// </summary>
    Protection,

    /// <summary>
    /// Changes the user's combat stance or mode, altering subsequent actions.
    /// </summary>
    Stance,

    /// <summary>
    /// Summons a creature or entity to assist in battle.
    /// </summary>
    Summon,

    /// <summary>
    /// Interrupts an enemy's action or channeling ability.
    /// </summary>
    Interruption,

    /// <summary>
    /// Sets up a counterattack or retaliatory effect.
    /// </summary>
    Counter,

    /// <summary>
    /// Removes negative status effects from the caster.
    /// </summary>
    SelfCleanse,

    /// <summary>
    /// Sets up a delayed or charged action for a future turn.
    /// </summary>
    Preparation
}