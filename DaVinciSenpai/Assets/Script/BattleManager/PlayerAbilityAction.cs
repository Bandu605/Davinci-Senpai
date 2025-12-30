// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/PlayerAbilityAction.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;

/// <summary>
/// Represents a player's ability action with multiple effect-target pairings.
/// Extends the base AbilityAction to support complex targeting scenarios where
/// different effects can target different entities within the same ability usage.
/// </summary>
public class PlayerAbilityAction : AbilityAction
{
    /// <summary>
    /// List of effect-target pairings for this ability action.
    /// Allows for multiple effects to target different entities in a single ability use.
    /// </summary>
    public List<EffectTargetPair> EffectTargets { get; }

    /// <summary>
    /// Initializes a new player ability action with specified effect-target pairings.
    /// </summary>
    /// <param name="source">The fighter performing the ability</param>
    /// <param name="ability">The ability being used</param>
    /// <param name="effectTargets">List of effect-target pairs for this ability action</param>
    public PlayerAbilityAction(IFighter source, IAbility ability, List<EffectTargetPair> effectTargets) : base(source, ability)
    {
        EffectTargets = effectTargets;
    }
}