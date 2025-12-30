// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/EffectInstance.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;

namespace BattleSystem
{
    /// <summary>
    /// Represents an active instance of a status effect or condition applied during battle.
    /// Contains runtime data such as remaining duration, source, and targets.
    /// </summary>
    public class EffectInstance
    {
        /// <summary>
        /// Reference to the static effect template data (type, modifiers, base duration).
        /// </summary>
        public Effect Data { get; private set; }
        /// <summary>
        /// The fighter (character or enemy) who applied this effect.
        /// </summary>
        public IFighter Source { get; private set; }

        /// <summary>
        /// List of fighters currently affected by this effect instance.
        /// </summary>
        public List<IFighter> Targets { get; private set; }

        /// <summary>
        /// Remaining number of turns before the effect expires. Decremented each turn.
        /// </summary>
        public int Duration { get; set; }

        // ===================================================================
        // SOURCE ABILITY TRACKING
        // ===================================================================

        /// <summary>
        /// Name of the specific ability that created this effect instance.
        /// Used for debugging, logging, or ability-specific interactions.
        /// </summary>
        public string SourceAbilityName { get; private set; }

        /// <summary>
        /// Initializes a new instance of an active effect in battle.
        /// </summary>
        /// <param name="data">The static effect definition.</param>
        /// <param name="source">The fighter who applied the effect.</param>
        /// <param name="targets">The list of fighters receiving the effect.</param>
        /// <param name="sourceAbilityName">Optional name of the originating ability.</param>
        public EffectInstance(Effect data, IFighter source, List<IFighter> targets, string sourceAbilityName = "")
        {
            Data = data;
            Source = source;
            Targets = targets;
            Duration = data.durationTurns;
            SourceAbilityName = sourceAbilityName;
        }
    }
}