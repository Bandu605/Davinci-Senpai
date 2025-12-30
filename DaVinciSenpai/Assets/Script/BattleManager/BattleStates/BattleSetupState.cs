// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleStates/BattleSetupState.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using BattleSystem.UI;

namespace BattleSystem
{
    // ====================================================================================
    // BATTLE SETUP STATE
    // ====================================================================================
    /// <summary>
    /// Initial battle state responsible for setting up turn order and UI.
    /// Transitions to PlayerSelectionState once setup is complete.
    /// </summary>
    public class BattleSetupState : BattleState
    {
        // ================================
        // STATE LIFECYCLE
        // ================================

        /// <summary>
        /// Initializes battle setup phase.
        /// Calculates turn order, binds UI components, and transitions to player selection.
        /// </summary>
        /// <param name="battleManager">The BattleManager instance controlling the state machine</param>
        public override void OnEnter(BattleManager battleManager)
        {
            Debug.Log("BATTLE SETUP: Calculating turn order and starting player selection.");

            // Calculate initiative-based turn order
            battleManager.CalculateTurnOrder();

            // Initialize UI components
            if (BattleCombatUIController.Instance != null)
            {
                BattleCombatUIController.Instance.BindBattleManager(battleManager);
                BattleCombatUIController.Instance.ShowTurnOrderMessage();
                BattleCombatUIController.Instance.RefreshTurnOrder();
            }

            // Transition to player selection state
            battleManager.SetState(new PlayerSelectionState());
        }

        /// <summary>
        /// Update method for BattleSetupState (empty as setup is instantaneous).
        /// </summary>
        /// <param name="battleManager">The BattleManager instance</param>
        public override void OnUpdate(BattleManager battleManager) { }

        /// <summary>
        /// Cleanup method when exiting BattleSetupState.
        /// </summary>
        /// <param name="battleManager">The BattleManager instance</param>
        public override void OnExit(BattleManager battleManager) { }
    }
}