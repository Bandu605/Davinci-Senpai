// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleManager.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using FullOpaqueVFX; // Required for SpellData
using BattleSystem.UI; // Added for BattleCombatUIController

namespace BattleSystem
{
    /// <summary>
    /// Central manager for the turn-based combat system.
    /// Coordinates battle flow, manages fighters, processes abilities,
    /// and applies temporary effects.
    /// </summary>
    public class BattleManager : MonoBehaviour
    {
        /// <summary>
        /// Singleton instance for global access to BattleManager.
        /// </summary>
        public static BattleManager Instance { get; private set; }
        /// <summary>
        /// Current state of the battle system.
        /// </summary>
        private BattleState _currentState;

        /// <summary>
        /// List of heroes participating in the battle.
        /// </summary>
        public List<IFighter> heroes;

        /// <summary>
        /// List of enemies participating in the battle.
        /// </summary>
        public List<IFighter> enemies;

        /// <summary>
        /// Initial enemy count for XP calculation.
        /// </summary>
        private int _initialEnemyCount;

        /// <summary>
        /// Initial hero count for reference.
        /// </summary>
        private int _initialHeroCount;

        /// <summary>
        /// Order of turns for the current round.
        /// </summary>
        private List<IFighter> _turnOrder;

        /// <summary>
        /// Dictionary of chosen actions by each fighter.
        /// </summary>
        private Dictionary<IFighter, AbilityAction> _chosenActions;

        /// <summary>
        /// List of persistent effects that last across multiple turns.
        /// </summary>
        private List<EffectInstance> _persistentEffects;

        /// <summary>
        /// Counter tracking the current round number.
        /// </summary>
        private int _roundCounter = 0;

        [Header("Battle Settings")]
        [Tooltip("The base percentage chance to hit before stats are applied.")]
        public float baseHitChance = 75f;

        /// <summary>
        /// Initializes the Singleton pattern for BattleManager.
        /// </summary>
        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        /// <summary>
        /// Sets up a new battle with the given fighters.
        /// </summary>
        /// <param name="heroFighters">List of hero fighters</param>
        /// <param name="enemyFighters">List of enemy fighters</param>
        public void InitializeBattle(List<IFighter> heroFighters, List<IFighter> enemyFighters)
        {
            this.heroes = heroFighters;
            this.enemies = enemyFighters;

            // SAVE INITIAL COUNTS FOR XP CALCULATION
            _initialEnemyCount = enemies.Count;
            _initialHeroCount = heroes.Count;

            Debug.Log($"[BattleManager] Battle initialized: {_initialHeroCount} heroes vs {_initialEnemyCount} enemies");

            _chosenActions = new Dictionary<IFighter, AbilityAction>();
            _persistentEffects = new List<EffectInstance>();
            _roundCounter = 0;
            SetState(new BattleSetupState());
        }

        /// <summary>
        /// Calculates how many enemies have been defeated in the battle.
        /// Uses the initial saved counts for accurate XP calculation.
        /// </summary>
        /// <returns>Number of defeated enemies</returns>
        public int CalculateDefeatedEnemies()
        {
            if (_initialEnemyCount <= 0)
            {
                Debug.LogWarning("[BattleManager] Initial enemy count is 0 or negative");
                return 0;
            }

            // Count enemies still alive
            int aliveEnemies = 0;
            foreach (var enemy in enemies)
            {
                if (enemy != null && !enemy.IsDead())
                {
                    aliveEnemies++;
                }
            }

            int defeated = _initialEnemyCount - aliveEnemies;
            Debug.Log($"[BattleManager] Defeated enemies: {defeated} (Initial: {_initialEnemyCount}, Alive: {aliveEnemies})");

            // Ensure non-negative result
            return Mathf.Max(0, defeated);
        }

        /// <summary>
        /// Gets the initial number of enemies (for debugging).
        /// </summary>
        /// <returns>Initial enemy count</returns>
        public int GetInitialEnemyCount()
        {
            return _initialEnemyCount;
        }

        /// <summary>
        /// Updates the visibility of UI elements based on battle phase.
        /// </summary>
        /// <param name="isSelectionPhase">True if in player selection phase</param>
        private void UpdateUIVisibility(bool isSelectionPhase)
        {
            if (BattleCombatUIController.Instance == null) return;

            if (isSelectionPhase)
            {
                BattleCombatUIController.Instance.ShowActionSelection();
            }
            else
            {
                BattleCombatUIController.Instance.HideActionSelection();
            }
        }

        /// <summary>
        /// Transitions to a new battle state.
        /// </summary>
        /// <param name="newState">The state to transition to</param>
        public void SetState(BattleState newState)
        {
            _currentState?.OnExit(this);
            _currentState = newState;

            // MODIFIED: Update UI visibility based on state
            bool isSelectionPhase = newState is PlayerSelectionState;
            UpdateUIVisibility(isSelectionPhase);

            _currentState.OnEnter(this);
        }

        /// <summary>
        /// Updates the current battle state.
        /// </summary>
        private void Update() => _currentState?.OnUpdate(this);

        /// <summary>
        /// Calculates the turn order for the current round based on agility.
        /// </summary>
        public void CalculateTurnOrder()
        {
            _roundCounter++;
            Debug.Log($"<color=yellow>--- ROUND {_roundCounter} START ---</color>");

            // Clean up dead fighters first
            CleanupDeadFighters();

            _turnOrder = new List<IFighter>();
            _turnOrder.AddRange(heroes.Where(h => !h.IsDead()));
            _turnOrder.AddRange(enemies.Where(e => !e.IsDead()));
            _turnOrder = _turnOrder.OrderByDescending(f => f.getAttribute(AttributeType.Agility)).ToList();

            StringBuilder sb = new StringBuilder("<b>Turn Order:</b> ");
            foreach (var fighter in _turnOrder)
            {
                sb.Append($"{fighter.fighterName} ({fighter.getAttribute(AttributeType.Agility):F0} Agi) -> ");
            }
            if (_turnOrder.Count > 0) sb.Length -= 4;
            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// Adds a player's chosen action to the action queue.
        /// </summary>
        /// <param name="action">The ability action chosen by the player</param>
        public void AddPlayerAction(AbilityAction action)
        {
            if (action == null || action.Source == null) return;
            _chosenActions[action.Source] = action;
            Debug.Log($"<color=cyan>[ACTION CHOSEN]</color> {action.Source.fighterName} selects '{action.Ability.Name}'.");
            if (action.Ability.Type == AbilityType.Special)
            {
                action.Source.IncrementSpecialCounter();
            }
        }

        /// <summary>
        /// Coroutine that processes all queued abilities in order.
        /// </summary>
        public IEnumerator ProcessAbilityQueueRoutine()
        {
            Debug.Log("<color=orange>--- RESOLUTION PHASE ---</color>");

            // NEW: Ensure selection UI is hidden during resolution
            if (BattleCombatUIController.Instance != null)
                BattleCombatUIController.Instance.HideActionSelection();

            // Clean up dead fighters before starting
            CleanupDeadFighters();

            foreach (var fighter in _turnOrder) fighter.ResetBuffers();

            if (_persistentEffects.Count > 0)
            {
                Debug.Log("<b>Applying persistent effects...</b>");
                foreach (var effect in _persistentEffects)
                {
                    float duration = ApplyEffect(effect);
                    if (duration > 0) yield return new WaitForSeconds(duration);
                }
            }

            Debug.Log("<b>Processing new abilities...</b>");
            Queue<EffectInstance> newEffects = GenerateNewEffectQueue();
            while (newEffects.Count > 0)
            {
                var effect = newEffects.Dequeue();
                float duration = ApplyEffect(effect);

                if (duration > 0)
                {
                    yield return new WaitForSeconds(duration);
                }
                else
                {
                    yield return new WaitForSeconds(0.5f);
                }

                if (effect.Data.durationTurns > 1)
                {
                    _persistentEffects.Add(effect);
                }
            }

            _persistentEffects.ForEach(e => e.Duration--);
            _persistentEffects.RemoveAll(e => e.Duration <= 0 || e.Source.IsDead());

            foreach (var effect in _persistentEffects)
            {
                effect.Targets.RemoveAll(t => t.IsDead());
            }
            _persistentEffects.RemoveAll(e => e.Targets.Count == 0);

            LogAllFighterStats();

            // CLEANUP: Remove dead fighters from lists after round
            CleanupDeadFighters();

            // Update turn order to remove dead fighters
            _turnOrder = _turnOrder.Where(f => f != null && !f.IsDead()).ToList();

            yield return null;
        }

        /// <summary>
        /// Removes dead fighters from both heroes and enemies lists.
        /// </summary>
        private void CleanupDeadFighters()
        {
            // Remove dead enemies
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (enemies[i] == null || enemies[i].IsDead())
                {
                    enemies.RemoveAt(i);
                }
            }

            // Remove dead heroes
            for (int i = heroes.Count - 1; i >= 0; i--)
            {
                if (heroes[i] == null || heroes[i].IsDead())
                {
                    heroes.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Generates a queue of effect instances from chosen actions.
        /// </summary>
        /// <returns>Queue of effect instances to process</returns>
        private Queue<EffectInstance> GenerateNewEffectQueue()
        {
            var queue = new Queue<EffectInstance>();
            foreach (var fighter in _turnOrder)
            {
                if (fighter.SkipNextTurn)
                {
                    Debug.Log($"<color=orange>{fighter.fighterName} is interrupted and skips their turn!</color>");
                    fighter.SkipNextTurn = false;
                    continue;
                }

                if (_chosenActions.TryGetValue(fighter, out AbilityAction action))
                {
                    if (action is PlayerAbilityAction playerAction)
                    {
                        var sortedPairs = playerAction.EffectTargets.OrderBy(pair => IsBuffOrDebuff(pair.Effect.effectType) ? 0 : 1).ToList();
                        foreach (var effectTargetPair in sortedPairs)
                        {
                            queue.Enqueue(new EffectInstance(effectTargetPair.Effect, action.Source, effectTargetPair.Targets, action.Ability.Name));
                        }
                    }
                    else
                    {
                        var sortedEffects = action.Ability.Effects.OrderBy(e => IsBuffOrDebuff(e.effectType) ? 0 : 1).ToList();
                        foreach (var effectData in sortedEffects)
                        {
                            List<IFighter> chosenTargets = GetRandomTargets(fighter, effectData);
                            queue.Enqueue(new EffectInstance(effectData, fighter, chosenTargets, action.Ability.Name));
                        }
                    }
                }
            }
            _chosenActions.Clear();
            return queue;
        }

        /// <summary>
        /// Checks if an effect type is a buff or debuff.
        /// </summary>
        /// <param name="type">The effect type to check</param>
        /// <returns>True if the effect is a buff or debuff</returns>
        private bool IsBuffOrDebuff(EffectType type)
        {
            return type == EffectType.Buff_Self ||
                   type == EffectType.Buff_Ally ||
                   type == EffectType.Buff_All_Party ||
                   type == EffectType.Debuff_Enemy ||
                   type == EffectType.Debuff_All_Enemies;
        }

        /// <summary>
        /// Applies an effect instance to its targets.
        /// </summary>
        /// <param name="effectInstance">The effect instance to apply</param>
        /// <returns>Duration of VFX if any, otherwise 0</returns>
        private float ApplyEffect(EffectInstance effectInstance)
        {
            float vfxDuration = 0f;

            if (effectInstance.Data.spellVFX != null && BattleVFXController.Instance != null && effectInstance.Targets.Any())
            {
                var sourceFighter = effectInstance.Source as MonoBehaviour;
                var targetFighter = effectInstance.Targets[0] as MonoBehaviour;

                if (sourceFighter != null && targetFighter != null)
                {
                    // MODIFIED: Use new method for positioning
                    Vector3 sourcePos = GetSpellTargetPosition(sourceFighter, effectInstance.Data.spellVFX);
                    Vector3 targetPos = GetSpellTargetPosition(targetFighter, effectInstance.Data.spellVFX);
                    // ------------------------------------------------

                    Debug.Log($"[VFX Trace] Playing '{effectInstance.Data.spellVFX.name}' from {sourceFighter.name} at {sourcePos} to {targetFighter.name} at {targetPos}");

                    vfxDuration = BattleVFXController.Instance.PlaySpell(effectInstance.Data.spellVFX, sourcePos, targetPos, targetFighter.transform);
                }
                else
                {
                    Debug.LogError($"[VFX Trace] Failed to play spell. Source or Target is not a MonoBehaviour. Source: {effectInstance.Source}, Target: {effectInstance.Targets[0]}");
                }
            }

            foreach (var target in effectInstance.Targets)
            {
                if (target.IsDead()) continue;

                IFighter finalTarget = target;
                bool isDebuff = effectInstance.Data.effectType == EffectType.Debuff_Enemy || effectInstance.Data.effectType == EffectType.Debuff_All_Enemies;

                if (isDebuff && finalTarget.ActiveStance != null && finalTarget.ActiveStance.SourceAbilityName == "Reflection")
                {
                    float reflectionChance = finalTarget.ActiveStance.Data.EffectComponentStat.Value;
                    if (Random.Range(0, 100f) < reflectionChance)
                    {
                        Debug.Log($"<color=magenta>REFLECTION!</color> {finalTarget.fighterName} reflects the debuff back to {effectInstance.Source.fighterName}!");
                        finalTarget = effectInstance.Source;
                    }
                }

                if (effectInstance.Data.effectType == EffectType.Phisical_Damage && heroes.Contains(finalTarget))
                {
                    IFighter protector = heroes.FirstOrDefault(h => !h.IsDead() && h != finalTarget && h.ActiveProtection != null && h.ActiveProtection.SourceAbilityName == "Human Wall");
                    if (protector != null)
                    {
                        Debug.Log($"<color=teal>HUMAN WALL!</color> {protector.fighterName} intercepts the attack meant for {finalTarget.fighterName}!");
                        finalTarget = protector;
                        protector.ActiveProtection = null;
                    }
                }

                if (finalTarget.IsServantSacrificeActive)
                {
                    List<IFighter> allies = heroes.Where(h => !h.IsDead() && h != finalTarget).ToList();
                    if (allies.Any())
                    {
                        IFighter sacrifice = allies[Random.Range(0, allies.Count)];
                        Debug.Log($"<color=maroon>SERVANT SACRIFICE!</color> {sacrifice.fighterName} takes the hit for {finalTarget.fighterName}!");
                        finalTarget = sacrifice;
                        target.IsServantSacrificeActive = false;
                    }
                }

                float damageMultiplier = 1.0f;
                string hitType = "Normal Hit";
                bool isOffensiveAction = effectInstance.Data.effectType == EffectType.Phisical_Damage ||
                                         effectInstance.Data.effectType == EffectType.Magical_Damage ||
                                         isDebuff ||
                                         effectInstance.Data.effectType == EffectType.Interruption;

                if (effectInstance.Source.IsAbsoluteFormReady && isOffensiveAction)
                {
                    Debug.Log($"<color=yellow>ABSOLUTE FORM!</color> {effectInstance.Source.fighterName}'s attack is empowered!");
                    damageMultiplier = 2.0f;
                    hitType = "<color=yellow>Absolute Hit!</color>";
                    effectInstance.Source.IsAbsoluteFormReady = false;
                }
                else if (isOffensiveAction)
                {
                    float attackerACC = effectInstance.Source.getAttribute(AttributeType.Accuracy) + effectInstance.Data.moveAccuracy;
                    float agiDifference = effectInstance.Source.getAttribute(AttributeType.Agility) - finalTarget.getAttribute(AttributeType.Agility);
                    float hitRate = baseHitChance + attackerACC + agiDifference;
                    hitRate = Mathf.Max(5f, hitRate);

                    if (Random.Range(0, 100f) > Mathf.Min(hitRate, 95f))
                    {
                        Debug.Log($"<color=grey>{effectInstance.Source.fighterName}'s attack on {finalTarget.fighterName} MISSED! (Hit Rate: {hitRate:F0}%)</color>");
                        continue;
                    }

                    if (effectInstance.Data.effectType == EffectType.Phisical_Damage || effectInstance.Data.effectType == EffectType.Magical_Damage)
                    {
                        if (hitRate > 200) { hitType = "<color=red>Fatal Hit!</color>"; damageMultiplier = 3.0f; }
                        else if (hitRate > 150) { hitType = "<color=orange>Destructive Hit!</color>"; damageMultiplier = 2.0f; }
                        else if (hitRate > 100) { hitType = "<color=yellow>Powerful Hit!</color>"; damageMultiplier = 1.5f; }
                    }
                }

                float value = CalculateEffectiveModification(effectInstance.Source, effectInstance.Data);
                value *= damageMultiplier;

                AttributeType targetAttribute = effectInstance.Data.EffectComponentStat.AttributeType;

                switch (effectInstance.Data.effectType)
                {
                    case EffectType.Phisical_Damage:
                        float oldHp = finalTarget.currentHp;
                        DamageResult result = finalTarget.TakeDamage(value);
                        StringBuilder logMessage = new StringBuilder();
                        logMessage.Append($"{hitType} {effectInstance.Source.fighterName}'s <b>{effectInstance.Data.effectType}</b> hits {finalTarget.fighterName} for <b>{value:F0}</b> damage. ");
                        if (result.DamageAbsorbed > 0) logMessage.Append($"Shield absorbed {result.DamageAbsorbed:F0}. ");
                        logMessage.Append($"HP: {oldHp:F0} -> {result.NewHp:F0}");
                        Debug.Log(logMessage.ToString());

                        if (finalTarget.ActiveCounter != null && finalTarget.ActiveCounter.SourceAbilityName == "Feline Counterattack")
                        {
                            float counterDamage = CalculateEffectiveModification(finalTarget, finalTarget.ActiveCounter.Data);
                            Debug.Log($"<color=blue>COUNTERATTACK!</color> {finalTarget.fighterName} counters for {counterDamage:F0} damage!");
                            effectInstance.Source.TakeDamage(counterDamage);
                        }
                        break;
                    case EffectType.Magical_Damage:
                        if (finalTarget.ActiveCounter != null && finalTarget.ActiveCounter.SourceAbilityName == "Counter Magic")
                        {
                            if (Random.Range(0, 100f) < 75f)
                            {
                                float reflectedDamage = value * 0.5f;
                                Debug.Log($"<color=blue>COUNTER MAGIC!</color> {finalTarget.fighterName} negates the magic and reflects {reflectedDamage:F0} damage!");
                                effectInstance.Source.TakeDamage(reflectedDamage);
                                finalTarget.ActiveCounter = null;
                                break;
                            }
                        }

                        float oldMagHp = finalTarget.currentHp;
                        DamageResult magResult = finalTarget.TakeDamage(value);
                        StringBuilder magLog = new StringBuilder();
                        magLog.Append($"{hitType} {effectInstance.Source.fighterName}'s <b>{effectInstance.Data.effectType}</b> hits {finalTarget.fighterName} for <b>{value:F0}</b> damage. ");
                        if (magResult.DamageAbsorbed > 0) magLog.Append($"Shield absorbed {magResult.DamageAbsorbed:F0}. ");
                        magLog.Append($"HP: {oldMagHp:F0} -> {magResult.NewHp:F0}");
                        Debug.Log(magLog.ToString());
                        break;
                    case EffectType.Heal_Self:
                    case EffectType.Heal_Ally:
                        float oldHealHp = finalTarget.currentHp;
                        finalTarget.Heal(value);
                        Debug.Log($"{effectInstance.Source.fighterName}'s <b>{effectInstance.Data.effectType}</b> heals {finalTarget.fighterName} for <b>{value:F0}</b>. HP: {oldHealHp:F0} -> {finalTarget.currentHp:F0}");
                        break;
                    case EffectType.Buff_Self:
                    case EffectType.Buff_Ally:
                    case EffectType.Buff_All_Party:
                    case EffectType.Debuff_Enemy:
                    case EffectType.Debuff_All_Enemies:
                        finalTarget.ApplyBuff(targetAttribute, value);
                        Debug.Log($"{effectInstance.Source.fighterName}'s <b>{effectInstance.Data.effectType}</b> affects {finalTarget.fighterName}'s {targetAttribute} by <b>{value:F0}</b>.");
                        break;
                    case EffectType.Protection:
                        if (effectInstance.SourceAbilityName == "Human Wall")
                        {
                            finalTarget.ActiveProtection = effectInstance;
                            Debug.Log($"{finalTarget.fighterName} becomes a <b>Human Wall</b>!");
                        }
                        else if (effectInstance.SourceAbilityName == "Servant Sacrifice")
                        {
                            finalTarget.IsServantSacrificeActive = true;
                            Debug.Log($"{finalTarget.fighterName} prepares a <b>Servant Sacrifice</b>!");
                        }
                        else
                        {
                            finalTarget.ApplyBuff(AttributeType.Hp, value);
                            Debug.Log($"{effectInstance.Source.fighterName}'s <b>{effectInstance.Data.effectType}</b> grants {finalTarget.fighterName} a <b>{value:F0}</b> HP shield.");
                        }
                        break;
                    case EffectType.Stance:
                        finalTarget.ActiveStance = effectInstance;
                        Debug.Log($"{finalTarget.fighterName} enters the <b>{effectInstance.SourceAbilityName}</b> stance!");
                        break;
                    case EffectType.Counter:
                        finalTarget.ActiveCounter = effectInstance;
                        Debug.Log($"{finalTarget.fighterName} prepares to <b>{effectInstance.SourceAbilityName}</b>!");
                        break;
                    case EffectType.Interruption:
                        if (finalTarget.IsAbsoluteFormReady)
                        {
                            Debug.Log($"{finalTarget.fighterName}'s Absolute Form prevents interruption!");
                            break;
                        }
                        if (Random.Range(0, 100f) < value)
                        {
                            bool targetHasActed = !_turnOrder.Contains(finalTarget);
                            if (targetHasActed)
                            {
                                finalTarget.SkipNextTurn = true;
                                Debug.Log($"<color=orange>{finalTarget.fighterName} is interrupted! They will skip their next turn.</color>");
                            }
                            else
                            {
                                if (_chosenActions.ContainsKey(finalTarget))
                                {
                                    _chosenActions.Remove(finalTarget);
                                    Debug.Log($"<color=orange>{finalTarget.fighterName} is interrupted and loses their action this turn!</color>");
                                }
                            }
                        }
                        else
                        {
                            Debug.Log($"{finalTarget.fighterName} resisted the interruption!");
                        }
                        break;
                    case EffectType.SelfCleanse:
                        if (effectInstance.SourceAbilityName == "Perfect Balance")
                        {
                            int removedCount = _persistentEffects.RemoveAll(e => e.Targets.Contains(finalTarget) && (e.Data.effectType == EffectType.Debuff_Enemy || e.Data.effectType == EffectType.Debuff_All_Enemies));
                            if (removedCount > 0) Debug.Log($"<color=cyan>Perfect Balance!</color> {finalTarget.fighterName} cleansed {removedCount} debuff(s).");
                            else Debug.Log($"{finalTarget.fighterName} used Perfect Balance, but had no debuffs to cleanse.");
                        }
                        break;
                    case EffectType.Preparation:
                        if (effectInstance.SourceAbilityName == "Absolute Form")
                        {
                            effectInstance.Source.IsAbsoluteFormReady = true;
                            effectInstance.Source.SkipNextTurn = true;
                            Debug.Log($"<color=yellow>{effectInstance.Source.fighterName} is preparing Absolute Form and will skip their turn!</color>");
                        }
                        break;
                    case EffectType.Summon:
                        if (effectInstance.SourceAbilityName == "Echo of Despair")
                        {
                            HandleSummon(effectInstance.Source);
                        }
                        else if (effectInstance.SourceAbilityName == "Minion Summon")
                        {
                            HandleMinionSummon(effectInstance.Source);
                        }
                        break;
                }
            }
            return vfxDuration;
        }

        /// <summary>
        /// Handles the summoning of a shadow whisperer enemy.
        /// </summary>
        /// <param name="caster">The fighter who is summoning</param>
        private void HandleSummon(IFighter caster)
        {
            if (EnemyPartyManager.Instance == null)
            {
                Debug.LogError("Cannot summon: EnemyPartyManager instance not found.");
                return;
            }

            EnemySO template = EnemyPartyManager.Instance.GetSummonableEnemy("Shadow_Whisperer");
            if (template == null)
            {
                Debug.LogError("Cannot summon: 'Shadow_Whisperer' not found in summonable enemies list.");
                return;
            }

            int summonLevel = caster.currentLevel - 1;
            float statMultiplier = 0.75f;

            if (summonLevel <= 0)
            {
                summonLevel = 1;
                statMultiplier = 0.5f;
                Debug.Log("<color=purple>Summon weakened due to low caster level!</color>");
            }

            var summonData = new EnemyData
            {
                enemyCharacter = template.enemyType,
                enemyName = "Shadow Whisperer (Summon)",
                level = summonLevel,
                enemyAbilities = new List<AbilityData>(template.abilities),
                prefab = template.enemyPrefab
            };

            summonData.baseStats = new CharacterStats
            {
                hp = (int)(caster.OriginatingData.baseStats.hp * statMultiplier),
                agility = (int)(caster.OriginatingData.baseStats.agility * statMultiplier),
                strength = (int)(caster.OriginatingData.baseStats.strength * statMultiplier),
                magic = (int)(caster.OriginatingData.baseStats.magic * statMultiplier),
                accuracy = (int)(caster.OriginatingData.baseStats.accuracy * statMultiplier)
            };

            Vector3 spawnPos = GetFighterCenter(enemies.LastOrDefault() as MonoBehaviour) + new Vector3(0, 0, -2);

            GameObject instance = Instantiate(summonData.prefab, spawnPos, Quaternion.identity);
            instance.name = summonData.enemyName;
            instance.transform.LookAt(new Vector3(0, instance.transform.position.y, 0));

            Enemy enemyComponent = instance.AddComponent<Enemy>();
            enemyComponent.Initialize(summonData);

            enemies.Add(enemyComponent);

            Debug.Log($"<color=purple>{caster.fighterName} summons a {summonData.enemyName} (Lvl {summonLevel}) to the battle!</color>");
        }

        /// <summary>
        /// Handles the summoning of a minion gargoyle.
        /// </summary>
        /// <param name="caster">The fighter who is summoning</param>
        private void HandleMinionSummon(IFighter caster)
        {
            if (EnemyPartyManager.Instance == null)
            {
                Debug.LogError("Cannot summon: EnemyPartyManager instance not found.");
                return;
            }

            EnemySO template = EnemyPartyManager.Instance.GetSummonableEnemy("Ink_Gargoyle");
            if (template == null)
            {
                Debug.LogError("Cannot summon: 'Ink_Gargoyle' not found in summonable enemies list.");
                return;
            }

            var summonData = new EnemyData
            {
                enemyCharacter = template.enemyType,
                enemyName = "Minion Gargoyle",
                level = 1,
                enemyAbilities = new List<AbilityData>(template.abilities),
                prefab = template.enemyPrefab
            };

            summonData.baseStats = new CharacterStats
            {
                hp = 300,
                strength = 25,
                agility = 30,
                magic = 5,
                accuracy = 50
            };

            Vector3 spawnPos = GetFighterCenter(enemies.LastOrDefault() as MonoBehaviour) + new Vector3(0, 0, -2);

            GameObject instance = Instantiate(summonData.prefab, spawnPos, Quaternion.identity);
            instance.name = summonData.enemyName;
            instance.transform.LookAt(new Vector3(0, instance.transform.position.y, 0));

            Enemy enemyComponent = instance.AddComponent<Enemy>();
            enemyComponent.Initialize(summonData);

            enemies.Add(enemyComponent);

            Debug.Log($"<color=purple>{caster.fighterName} summons a Minion Gargoyle!</color>");
        }

        // --- NEW: Smart Positioning Logic ---
        /// <summary>
        /// Gets the appropriate position for spell VFX based on spell type.
        /// </summary>
        /// <param name="fighter">The fighter to position the spell at</param>
        /// <param name="spellData">The spell data containing VFX information</param>
        /// <returns>The calculated position for the spell VFX</returns>
        private Vector3 GetSpellTargetPosition(MonoBehaviour fighter, SpellData spellData)
        {
            if (fighter == null) return Vector3.zero;

            // Check for special spell names
            if (spellData != null && (spellData.name.ToLower().Contains("nova") ||
                                     spellData.name.ToLower().Contains("rain") ||
                                     spellData.name.ToLower().Contains("shield")))
            {
                // Try to find ground
                RaycastHit hit;
                if (Physics.Raycast(fighter.transform.position + Vector3.up, Vector3.down, out hit, 5f))
                {
                    return hit.point;
                }
                // Fallback to feet position
                return fighter.transform.position;
            }

            // Default behavior: Center of collider
            Collider collider = fighter.GetComponent<Collider>();
            if (collider != null)
            {
                return collider.bounds.center;
            }
            return fighter.transform.position;
        }
        // ------------------------------------

        /// <summary>
        /// Gets the center position of a fighter's collider.
        /// </summary>
        /// <param name="fighter">The fighter to get the center of</param>
        /// <returns>The center position of the fighter's collider</returns>
        private Vector3 GetFighterCenter(MonoBehaviour fighter)
        {
            if (fighter == null) return Vector3.zero;
            Collider collider = fighter.GetComponent<Collider>();
            if (collider != null) return collider.bounds.center;
            return fighter.transform.position;
        }

        /// <summary>
        /// Calculates the effective value of a modification based on source stats and effect data.
        /// </summary>
        /// <param name="source">The source fighter</param>
        /// <param name="effectData">The effect data</param>
        /// <returns>The calculated modification value</returns>
        private float CalculateEffectiveModification(IFighter source, Effect effectData)
        {
            var componentStat = effectData.EffectComponentStat;
            float sourceStat;
            bool isBuffDebuff = effectData.effectType.ToString().Contains("Buff") || effectData.effectType.ToString().Contains("Debuff");

            if (componentStat.CalculateType != CalculateType.Sum && isBuffDebuff)
            {
                switch (componentStat.AttributeType)
                {
                    case AttributeType.Agility: sourceStat = source.currentAgility; break;
                    case AttributeType.Strength: sourceStat = source.currentStrength; break;
                    case AttributeType.Magic: sourceStat = source.currentMagic; break;
                    case AttributeType.Accuracy: sourceStat = source.currentAccuracy; break;
                    default: sourceStat = 0; break;
                }
            }
            else
            {
                sourceStat = source.getAttribute(componentStat.AttributeType);
            }

            switch (componentStat.CalculateType)
            {
                case CalculateType.Mux: return sourceStat * componentStat.Value;
                case CalculateType.Percent: return (sourceStat / 100) * componentStat.Value;
                case CalculateType.Sum: default: return componentStat.Value;
            }
        }

        /// <summary>
        /// Gets random targets for an ability based on effect data.
        /// </summary>
        /// <param name="source">The source fighter</param>
        /// <param name="effectData">The effect data</param>
        /// <returns>List of randomly selected targets</returns>
        public List<IFighter> GetRandomTargets(IFighter source, Effect effectData)
        {
            List<IFighter> validTargets = GetValidTargets(source, effectData.effectType).ToList();
            List<IFighter> chosenTargets = new List<IFighter>();

            if (effectData.numberOfTargets >= 100)
            {
                chosenTargets.AddRange(validTargets);
            }
            else
            {
                int numToSelect = Mathf.Min(effectData.numberOfTargets, validTargets.Count);
                for (int i = 0; i < numToSelect; i++)
                {
                    int rand = Random.Range(0, validTargets.Count);
                    chosenTargets.Add(validTargets[rand]);
                    validTargets.RemoveAt(rand);
                }
            }
            return chosenTargets;
        }

        /// <summary>
        /// Gets valid targets for an effect type.
        /// </summary>
        /// <param name="source">The source fighter</param>
        /// <param name="effectType">The type of effect</param>
        /// <returns>List of valid targets</returns>
        public List<IFighter> GetValidTargets(IFighter source, EffectType effectType)
        {
            bool isHero = heroes.Contains(source);
            switch (effectType)
            {
                case EffectType.Heal_Self:
                case EffectType.Buff_Self:
                case EffectType.Stance:
                case EffectType.Counter:
                case EffectType.SelfCleanse:
                case EffectType.Protection:
                case EffectType.Preparation:
                case EffectType.Summon:
                    return new List<IFighter> { source };
                case EffectType.Heal_Ally:
                case EffectType.Buff_Ally:
                case EffectType.Buff_All_Party:
                    return isHero ? heroes.Where(h => !h.IsDead()).ToList() : enemies.Where(e => !e.IsDead()).ToList();
                case EffectType.Phisical_Damage:
                case EffectType.Magical_Damage:
                case EffectType.Debuff_Enemy:
                case EffectType.Debuff_All_Enemies:
                case EffectType.Interruption:
                    return isHero ? enemies.Where(e => !e.IsDead()).ToList() : heroes.Where(h => !h.IsDead()).ToList();
                default:
                    return new List<IFighter>();
            }
        }

        /// <summary>
        /// Checks if the battle is over (all heroes or all enemies dead).
        /// </summary>
        /// <returns>True if battle is over, false otherwise</returns>
        public bool IsBattleOver()
        {
            // Clean up dead fighters first
            CleanupDeadFighters();
            return heroes.All(h => h.IsDead()) || enemies.All(e => e.IsDead());
        }

        /// <summary>
        /// Logs the current stats of all fighters for debugging.
        /// </summary>
        private void LogAllFighterStats()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<b>--- END OF ROUND STATS ---</b>");

            sb.AppendLine("<b><color=green>Heroes:</color></b>");
            foreach (var hero in heroes)
            {
                if (hero.IsDead()) sb.AppendLine($"- {hero.fighterName}: <color=red>DEAD</color>");
                else
                {
                    sb.AppendLine($"- <b>{hero.fighterName}</b> | HP: {hero.currentHp:F0}");
                    sb.AppendLine($"    AGI: {hero.currentAgility:F0} -> <color=white><b>{hero.getAttribute(AttributeType.Agility):F0}</b></color> | STR: {hero.currentStrength:F0} -> <color=white><b>{hero.getAttribute(AttributeType.Strength):F0}</b></color> | MAG: {hero.currentMagic:F0} -> <color=white><b>{hero.getAttribute(AttributeType.Magic):F0}</b></color> | ACC: {hero.currentAccuracy:F0} -> <color=white><b>{hero.getAttribute(AttributeType.Accuracy):F0}</b></color>");
                }
            }

            sb.AppendLine("<b><color=red>Enemies:</color></b>");
            foreach (var enemy in enemies)
            {
                if (enemy.IsDead()) sb.AppendLine($"- {enemy.fighterName}: <color=red>DEAD</color>");
                else
                {
                    sb.AppendLine($"- <b>{enemy.fighterName}</b> | HP: {enemy.currentHp:F0}");
                    sb.AppendLine($"    AGI: {enemy.currentAgility:F0} -> <color=white><b>{enemy.getAttribute(AttributeType.Agility):F0}</b></color> | STR: {enemy.currentStrength:F0} -> <color=white><b>{enemy.getAttribute(AttributeType.Strength):F0}</b></color> | MAG: {enemy.currentMagic:F0} -> <color=white><b>{enemy.getAttribute(AttributeType.Magic):F0}</b></color> | ACC: {enemy.currentAccuracy:F0} -> <color=white><b>{enemy.getAttribute(AttributeType.Accuracy):F0}</b></color>");
                }
            }

            Debug.Log(sb.ToString());
        }
    }
}