// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleStates/PlayerSelectionState.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BattleSystem.UI;

namespace BattleSystem
{
    // ====================================================================================
    // PLAYER SELECTION STATE
    // ====================================================================================
    /// <summary>
    /// State managing player-controlled hero action selection.
    /// Handles UI interaction for ability/item selection and targeting for multiple ability effects.
    /// </summary>
    public class PlayerSelectionState : BattleState
    {
        // Hero tracking
        private List<IFighter> _heroesWithActions;     // Heroes who have already chosen actions
        private IFighter _currentHero;                 // Currently active hero for selection
        private IAbility _selectedAbility;             // Currently selected ability

        // Targeting system
        private Queue<Effect> _effectsToTarget;        // Effects remaining to be targeted
        private Effect _currentEffectBeingTargeted;    // Current effect being targeted
        private List<EffectTargetPair> _collectedEffectTargets; // Collected effect-target pairs

        // Targeting state
        private bool _isTargeting;                     // Whether currently in targeting mode
        private int _targetsToSelectCount;             // Number of targets needed for current effect
        private List<IFighter> _currentSelectedTargets; // Currently selected targets for the effect

        // ================================
        // STATE LIFECYCLE
        // ================================

        /// <summary>
        /// Initializes player selection phase.
        /// Sets up UI event handlers and prepares for player input.
        /// </summary>
        /// <param name="battleManager">The BattleManager instance controlling the state machine</param>
        public override void OnEnter(BattleManager battleManager)
        {
            Debug.Log("[PlayerSelectionState] OnEnter called.");

            // --- MODIFIED: Ensure selection UI is visible ---
            if (BattleCombatUIController.Instance != null)
                BattleCombatUIController.Instance.ShowActionSelection();

            _heroesWithActions = new List<IFighter>();

            if (BattleCombatUIController.Instance == null)
            {
                Debug.LogError("[PlayerSelectionState] CRITICAL: BattleCombatUIController.Instance is NULL!");
                return;
            }

            // Subscribe to UI events
            BattleCombatUIController.OnAbilitySelected -= HandleAbilitySelected;
            BattleCombatUIController.OnAbilitySelected += HandleAbilitySelected;

            BattleCombatUIController.OnTargetClicked -= HandleTargetClicked;
            BattleCombatUIController.OnTargetClicked += HandleTargetClicked;

            BattleCombatUIController.OnItemSelected -= HandleItemSelected;
            BattleCombatUIController.OnItemSelected += HandleItemSelected;

            BattleCombatUIController.Instance.OnHeroClicked -= HandleHeroClicked;
            BattleCombatUIController.Instance.OnHeroClicked += HandleHeroClicked;

            // Validate hero list
            if (battleManager.heroes == null)
            {
                Debug.LogError("[PlayerSelectionState] CRITICAL: battleManager.heroes is NULL!");
                return;
            }

            var livingHeroes = battleManager.heroes.Where(h => h != null && !h.IsDead()).ToList();
            Debug.Log("[PlayerSelectionState] Found living heroes: " + livingHeroes.Count);

            // Initialize UI
            BattleCombatUIController.Instance.BindBattleManager(battleManager);
            BattleCombatUIController.Instance.ShowTurnOrderMessage();
            BattleCombatUIController.Instance.RefreshTurnOrder();

            // Set first hero as current
            _currentHero = livingHeroes.FirstOrDefault();
            if (_currentHero != null)
            {
                BattleCombatUIController.Instance.SetCurrentHero(_currentHero);
            }

            BattleCombatUIController.Instance.EnterHeroSelectionMode();
        }

        /// <summary>
        /// Cleans up UI event subscriptions when exiting the state.
        /// </summary>
        /// <param name="battleManager">The BattleManager instance</param>
        public override void OnExit(BattleManager battleManager)
        {
            Debug.Log("[PlayerSelectionState] OnExit called.");

            // Unsubscribe from UI events
            BattleCombatUIController.OnAbilitySelected -= HandleAbilitySelected;
            BattleCombatUIController.OnTargetClicked -= HandleTargetClicked;
            BattleCombatUIController.OnItemSelected -= HandleItemSelected;

            if (BattleCombatUIController.Instance != null)
            {
                BattleCombatUIController.Instance.OnHeroClicked -= HandleHeroClicked;
                BattleCombatUIController.Instance.ExitTargetingMode();
            }
        }

        /// <summary>
        /// Update method for PlayerSelectionState (handled by UI events, not per-frame updates).
        /// </summary>
        /// <param name="battleManager">The BattleManager instance</param>
        public override void OnUpdate(BattleManager battleManager)
        {
            // No per-frame update needed - logic is handled by UI events
        }

        // ================================
        // UI EVENT HANDLERS
        // ================================

        /// <summary>
        /// Handles hero click events for selecting which hero acts next.
        /// </summary>
        /// <param name="hero">The clicked hero fighter</param>
        private void HandleHeroClicked(IFighter hero)
        {
            if (hero == null) return;

            if (_isTargeting)
            {
                Debug.Log("[PlayerSelectionState] Ignoring hero click during targeting.");
                return;
            }

            if (_heroesWithActions.Contains(hero))
            {
                Debug.LogWarning("[PlayerSelectionState] Hero already acted: " + hero.fighterName);
                return;
            }

            _currentHero = hero;
            BattleCombatUIController.Instance.SetCurrentHero(_currentHero);
        }

        /// <summary>
        /// Handles potion item selection and application.
        /// Applies effect immediately, consumes item from inventory, and refreshes UI.
        /// </summary>
        /// <param name="item">The selected potion item</param>
        private void HandleItemSelected(PotionItem item)
        {
            IFighter heroToUseItemOn = _currentHero;
            if (heroToUseItemOn == null)
            {
                heroToUseItemOn = BattleManager.Instance.heroes.FirstOrDefault(h => h != null && !h.IsDead());
            }

            if (heroToUseItemOn == null || item == null) return;

            // 1) Apply effect
            item.ApplyEffect(heroToUseItemOn);

            // 2) Consume from inventory
            if (BattleItemManager.Instance != null)
            {
                BattleItemManager.Instance.ConsumePotion(item);
            }

            // 3) Refresh UI immediately
            if (BattleCombatUIController.Instance != null)
            {
                BattleCombatUIController.Instance.ForceRefreshCurrentList();
            }
        }

        /// <summary>
        /// Handles ability selection and initiates targeting process for multiple effects.
        /// </summary>
        /// <param name="ability">The selected ability</param>
        private void HandleAbilitySelected(IAbility ability)
        {
            if (ability == null) return;

            Debug.Log("[PLAYER INPUT] Ability selected: " + ability.Name);

            _selectedAbility = ability;

            if (_currentHero == null)
                _currentHero = FindHeroForAbility(ability);

            if (_currentHero == null || _heroesWithActions.Contains(_currentHero))
            {
                if (_currentHero != null)
                    Debug.LogWarning("[PlayerSelectionState] Selected hero already acted: " + _currentHero.fighterName);
                return;
            }

            _collectedEffectTargets = new List<EffectTargetPair>();
            _effectsToTarget = new Queue<Effect>(ability.Effects.Where(e => e != null));

            BattleCombatUIController.Instance.BeginTargetingMode();
            ProcessNextEffectForTargeting();
        }

        // ================================
        // TARGETING SYSTEM
        // ================================

        /// <summary>
        /// Processes the next effect in the queue for targeting.
        /// Handles automatic targeting for self/auto effects and manual targeting for others.
        /// </summary>
        private void ProcessNextEffectForTargeting()
        {
            while (_effectsToTarget.Count > 0)
            {
                var nextEffect = _effectsToTarget.Peek();
                Debug.Log("[Targeting] Processing effect: " + nextEffect.effectType);

                bool isSelf = nextEffect.effectType.ToString().Contains("_Self");
                bool isAuto = isSelf || nextEffect.numberOfTargets >= 100 || nextEffect.randomTarget;

                if (isAuto)
                {
                    _effectsToTarget.Dequeue();

                    List<IFighter> autoTargets = BattleManager.Instance.GetRandomTargets(_currentHero, nextEffect);
                    Debug.Log("[Targeting] Auto-selected targets: " +
                              string.Join(", ", autoTargets.Select(t => t.fighterName)));

                    _collectedEffectTargets.Add(new EffectTargetPair(nextEffect, autoTargets));
                    continue;
                }

                _currentEffectBeingTargeted = _effectsToTarget.Dequeue();
                _isTargeting = true;
                _targetsToSelectCount = _currentEffectBeingTargeted.numberOfTargets;
                _currentSelectedTargets = new List<IFighter>();

                List<IFighter> validTargets =
                    BattleManager.Instance.GetValidTargets(_currentHero, _currentEffectBeingTargeted.effectType);

                BattleCombatUIController.Instance.UpdateTargetingVisuals(validTargets, _currentSelectedTargets);
                BattleCombatUIController.Instance.SetTargetingHint(
                    "Select " + _targetsToSelectCount +
                    " targets for " + _selectedAbility.Name +
                    " (" + _currentEffectBeingTargeted.effectType + ")"
                );

                return;
            }

            FinalizeAction();
        }

        /// <summary>
        /// Handles target click events during manual targeting.
        /// Implements toggle selection and smart targeting logic for subsequent effects.
        /// </summary>
        /// <param name="target">The clicked target fighter</param>
        private void HandleTargetClicked(IFighter target)
        {
            if (target == null) return;

            Debug.Log("[PLAYER INPUT] Target clicked: " + target.fighterName);

            if (!_isTargeting || _currentEffectBeingTargeted == null) return;

            List<IFighter> validTargetsForEffect =
                BattleManager.Instance.GetValidTargets(_currentHero, _currentEffectBeingTargeted.effectType);

            if (!validTargetsForEffect.Contains(target)) return;

            // Toggle selection
            if (!_currentSelectedTargets.Contains(target))
            {
                if (_currentSelectedTargets.Count < _targetsToSelectCount)
                    _currentSelectedTargets.Add(target);
            }
            else
            {
                _currentSelectedTargets.Remove(target);
            }

            BattleCombatUIController.Instance.UpdateTargetingVisuals(validTargetsForEffect, _currentSelectedTargets);

            if (_currentSelectedTargets.Count >= _targetsToSelectCount)
            {
                Debug.Log("[Targeting] Manual selection complete: " +
                          string.Join(", ", _currentSelectedTargets.Select(t => t.fighterName)));

                _collectedEffectTargets.Add(
                    new EffectTargetPair(_currentEffectBeingTargeted, new List<IFighter>(_currentSelectedTargets))
                );

                // Smart Targeting Logic
                List<Effect> remainingEffects = _effectsToTarget.ToList();
                _effectsToTarget.Clear();

                foreach (var effect in remainingEffects)
                {
                    bool auto = effect.effectType.ToString().Contains("_Self") ||
                                effect.numberOfTargets >= 100 ||
                                effect.randomTarget;

                    bool handled = false;

                    if (!auto)
                    {
                        if (effect.numberOfTargets == _currentSelectedTargets.Count)
                        {
                            List<IFighter> validTargets = BattleManager.Instance.GetValidTargets(_currentHero, effect.effectType);
                            if (_currentSelectedTargets.All(t => validTargets.Contains(t)))
                            {
                                _collectedEffectTargets.Add(
                                    new EffectTargetPair(effect, new List<IFighter>(_currentSelectedTargets))
                                );
                                handled = true;
                                Debug.Log("[Targeting] Auto-applying selected targets to subsequent effect: " + effect.effectType);
                            }
                        }
                    }

                    if (!handled) _effectsToTarget.Enqueue(effect);
                }

                _isTargeting = false;
                ProcessNextEffectForTargeting();
            }
        }

        // ================================
        // ACTION FINALIZATION
        // ================================

        /// <summary>
        /// Finalizes the action creation and transitions to next hero or enemy selection.
        /// </summary>
        private void FinalizeAction()
        {
            BattleCombatUIController.Instance.ExitTargetingMode();

            if (_currentHero == null || _selectedAbility == null) return;

            Debug.Log("[Finalize] Action created for " + _currentHero.fighterName +
                      " ability=" + _selectedAbility.Name +
                      " effects=" + _collectedEffectTargets.Count);

            var action = new PlayerAbilityAction(_currentHero, _selectedAbility, _collectedEffectTargets);
            BattleManager.Instance.AddPlayerAction(action);

            _heroesWithActions.Add(_currentHero);

            BattleCombatUIController.Instance.NotifyActionChosen(_currentHero, _selectedAbility);
            BattleCombatUIController.Instance.RefreshTurnOrder();

            var livingHeroesCount = BattleManager.Instance.heroes.Count(h => h != null && !h.IsDead());
            if (_heroesWithActions.Count >= livingHeroesCount)
            {
                BattleManager.Instance.SetState(new EnemySelectionState());
                return;
            }

            var next = BattleManager.Instance.heroes
                .Where(h => h != null && !h.IsDead())
                .FirstOrDefault(h => !_heroesWithActions.Contains(h));

            if (next != null)
            {
                _currentHero = next;
                BattleCombatUIController.Instance.SetCurrentHero(_currentHero);
                BattleCombatUIController.Instance.EnterHeroSelectionMode();
            }
        }

        // ================================
        // HELPER METHODS
        // ================================

        /// <summary>
        /// Finds which hero owns a selected ability.
        /// </summary>
        /// <param name="ability">The ability to find owner for</param>
        /// <returns>The hero that owns the ability, or null if not found</returns>
        private IFighter FindHeroForAbility(IAbility ability)
        {
            return BattleManager.Instance.heroes.FirstOrDefault(hero => hero != null && hero.abilities.Contains(ability));
        }
    }
}