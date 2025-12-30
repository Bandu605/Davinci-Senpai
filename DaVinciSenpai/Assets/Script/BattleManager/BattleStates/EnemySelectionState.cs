// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleStates/EnemySelectionState.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Linq;
using UnityEngine;
using BattleSystem.UI;

namespace BattleSystem
{
    // ====================================================================================
    // ENEMY SELECTION STATE
    // ====================================================================================
    /// <summary>
    /// State responsible for AI-controlled enemy action selection.
    /// Determines and queues abilities for all living enemies based on available options.
    /// </summary>
    public class EnemySelectionState : BattleState
    {
        // ================================
        // STATE LIFECYCLE
        // ================================

        /// <summary>
        /// Initializes enemy selection phase.
        /// Hides player UI, selects random abilities for each living enemy, and queues their actions.
        /// Transitions to ResolutionPhaseState when complete.
        /// </summary>
        /// <param name="battleManager">The BattleManager instance controlling the state machine</param>
        public override void OnEnter(BattleManager battleManager)
        {
            Debug.Log("<color=red>--- ENEMY SELECTION PHASE ---</color>");

            // Hide move selection UI during enemy selection phase
            if (BattleCombatUIController.Instance != null)
                BattleCombatUIController.Instance.HideActionSelection();

            // Process each living enemy
            foreach (var enemy in battleManager.enemies.Where(e => !e.IsDead()))
            {
                // Get available abilities, filtering out specials if limit reached
                var availableAbilities = enemy.abilities.AsEnumerable();
                if (enemy.specialUsed >= 2)
                {
                    availableAbilities = availableAbilities.Where(a => a.Type != AbilityType.Special);
                }

                // Skip enemy if no abilities are available
                if (!availableAbilities.Any())
                {
                    Debug.Log($"{enemy.fighterName} has no available abilities and skips their turn.");
                    continue;
                }

                // Select random ability from available options
                IAbility chosenAbility = availableAbilities.ElementAt(Random.Range(0, availableAbilities.Count()));

                // Create and queue ability action
                var action = new AbilityAction(enemy, chosenAbility);
                battleManager.AddPlayerAction(action);
            }

            // Transition to resolution phase
            battleManager.SetState(new ResolutionPhaseState());
        }

        /// <summary>
        /// Update method for EnemySelectionState (empty as selection is instantaneous).
        /// </summary>
        /// <param name="battleManager">The BattleManager instance</param>
        public override void OnUpdate(BattleManager battleManager) { }

        /// <summary>
        /// Cleanup method when exiting EnemySelectionState.
        /// </summary>
        /// <param name="battleManager">The BattleManager instance</param>
        public override void OnExit(BattleManager battleManager) { }
    }
}