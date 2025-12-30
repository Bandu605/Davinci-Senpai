// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/EffectTargetPair.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;

/// <summary>
/// Helper class to pair an Effect with its chosen targets.
/// Used within PlayerAbilityAction to store player-selected targets for each specific effect.
/// </summary>
public class EffectTargetPair
{
    /// <summary>
    /// The Effect instance to be applied.
    /// </summary>
    public Effect Effect { get; }
    /// <summary>
    /// The list of IFighter targets chosen for this specific effect.
    /// </summary>
    public List<IFighter> Targets { get; }

    /// <summary>
    /// Constructs a new EffectTargetPair.
    /// </summary>
    /// <param name="effect">The Effect to be paired with targets.</param>
    /// <param name="targets">The list of IFighter targets selected for the effect.</param>
    public EffectTargetPair(Effect effect, List<IFighter> targets)
    {
        Effect = effect;
        Targets = targets;
    }
}