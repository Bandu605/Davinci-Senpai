// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleState/ResolutionPhaseState.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using System.Collections;
using BattleSystem.UI;

namespace BattleSystem
{
    /// <summary>
    /// Battle state responsible for resolving queued abilities and determining battle progression.
    /// Executes all pending actions, checks for battle conclusion, and transitions to next appropriate state.
    /// </summary>
    public class ResolutionPhaseState : BattleState
    {
        /// <summary>
        /// Called when entering the resolution phase.
        /// Hides UI action selection and starts the turn resolution coroutine.
        /// </summary>
        /// <param name="battleManager">The BattleManager controlling the state machine.</param>
        public override void OnEnter(BattleManager battleManager)
        {
            // Hide UI action selection panel when entering resolution
            if (BattleCombatUIController.Instance != null)
                BattleCombatUIController.Instance.HideActionSelection();
            // Start the main resolution routine
            battleManager.StartCoroutine(ResolveTurnRoutine(battleManager));
        }

        // =========================================
        // TURN RESOLUTION ROUTINE
        // =========================================

        /// <summary>
        /// Main coroutine that processes all queued abilities and determines next battle state.
        /// Executes abilities sequentially, checks if battle is over, and transitions accordingly.
        /// </summary>
        /// <param name="battleManager">The BattleManager controlling the state machine.</param>
        /// <returns>IEnumerator for coroutine execution.</returns>
        private IEnumerator ResolveTurnRoutine(BattleManager battleManager)
        {
            // Process all abilities currently in the queue
            yield return battleManager.StartCoroutine(battleManager.ProcessAbilityQueueRoutine());

            // Check if battle has concluded (victory or defeat)
            if (battleManager.IsBattleOver())
            {
                Debug.Log("<color=yellow>--- BATTLE OVER! ---</color>");

                // ✅ ACTUAL TRANSITION TO END STATE
                battleManager.SetState(new BattleEndState());
                yield break;
            }
            else
            {
                // Battle continues - show action selection UI for next turn
                if (BattleCombatUIController.Instance != null)
                    BattleCombatUIController.Instance.ShowActionSelection();

                // Transition back to setup state for next turn
                battleManager.SetState(new BattleSetupState());
            }
        }

        /// <summary>
        /// Update method called each frame while in this state.
        /// No ongoing updates needed for resolution phase.
        /// </summary>
        /// <param name="battleManager">The BattleManager controlling the state machine.</param>
        public override void OnUpdate(BattleManager battleManager) { }

        /// <summary>
        /// Called when exiting the resolution phase.
        /// No cleanup needed as state transitions are handled in the routine.
        /// </summary>
        /// <param name="battleManager">The BattleManager controlling the state machine.</param>
        public override void OnExit(BattleManager battleManager) { }
    }
}