// -----------------------------------------------------------------------------------------
// File: Script/Enemy/SleepingEnemy.cs
// Version: betha 1.1.0
// Last Modified By: Ivan, Lorenzo
// -----------------------------------------------------------------------------------------
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Manages sleeping enemy behavior that wakes up when the player approaches and spawns a chasing enemy prefab.
/// Provides comprehensive battle trigger disabling, animation control, and player target injection
/// for the spawned enemy. Includes crouch detection to avoid waking sleeping enemies.
/// </summary>
public class SleepingEnemy : MonoBehaviour
{
    [Header("Prefabs")]
    [Tooltip("Prefabricated chasing enemy GameObject. Will be instantiated when the sleeping enemy wakes up.")]
    [SerializeField] private GameObject chasingPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool destroySleepingAfterSpawn = true;
    [SerializeField] private bool facePlayerOnSpawn = true;

    [Header("Wake Settings")]
    [SerializeField] private Transform player;
    [SerializeField] private float wakeDistance = 3f;
    [SerializeField] private float wakeDelaySeconds = 0.25f;

    [Header("Crouch Gate (optional)")]
    [SerializeField] private bool ignoreWakeIfCrouched = true;
    [SerializeField] private MovementSystem movementSystem;

    [Header("Animation (optional)")]
    [SerializeField] private Animator animator;
    [SerializeField] private string sleepingBool = "IsSleeping";
    [SerializeField] private string wakeTrigger = "Wake";

    [Header("No movement while sleeping")]
    [SerializeField] private bool lockMovementWhileSleeping = true;

    [Header("Battle Settings - CRITICAL!")]
    [Tooltip("IMMEDIATELY disable all BattleTrigger components on THIS sleeping GameObject")]
    [SerializeField] private bool disableBattleTriggersImmediately = true;

    [Tooltip("Also disable BattleTriggers on the spawned prefab")]
    [SerializeField] private bool disableBattleTriggersOnSpawned = true;

    [Tooltip("Additional components to disable IMMEDIATELY while sleeping")]
    [SerializeField] private Behaviour[] disableBehavioursWhileSleeping;

    private bool _waking;
    private Rigidbody _rb;
    private Behaviour[] _foundBattleBehaviours;

    // Complete list of battle trigger types (expanded)
    private string[] battleTriggerTypes = {
        "BattleTrigger", "BattleSystem", "CombatTrigger", "FightTrigger",
        "EnemyCombat", "AICombat", "CombatSystem", "FightSystem",
        "EnemyAttack", "AttackSystem", "AggroSystem", "DetectionSystem"
    };

    /// <summary>
    /// Initializes the sleeping enemy, disabling all battle components and setting up initial state.
    /// Finds required references and applies movement locks if configured.
    /// </summary>
    private void Awake()
    {
        if (spawnPoint == null) spawnPoint = transform;

        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (movementSystem == null && player != null)
            movementSystem = player.GetComponent<MovementSystem>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        _rb = GetComponent<Rigidbody>();

        // 🔴🔴🔴 FIRST THING: DISABLE ALL BATTLE COMPONENTS 🔴🔴🔴
        if (disableBattleTriggersImmediately)
        {
            DisableBattleComponentsImmediately();
        }

        // Disable other specified behaviors
        if (disableBehavioursWhileSleeping != null)
        {
            foreach (var b in disableBehavioursWhileSleeping)
                if (b != null) b.enabled = false;
        }

        // 🔒 Complete movement freeze
        if (lockMovementWhileSleeping)
            ApplySleepLock();

        // Animation sleep state (AFTER disabling battle components!)
        if (animator != null && !string.IsNullOrEmpty(sleepingBool))
            animator.SetBool(sleepingBool, true);
    }

    /// <summary>
    /// Performs additional safety checks to ensure battle components remain disabled.
    /// </summary>
    private void Start()
    {
        // Extra safety check
        if (disableBattleTriggersImmediately && _foundBattleBehaviours != null)
        {
            foreach (var behaviour in _foundBattleBehaviours)
            {
                if (behaviour != null && behaviour.enabled)
                {
                    Debug.LogWarning($"[SleepingEnemy] Component {behaviour.GetType().Name} was still enabled, disabling now...", this);
                    behaviour.enabled = false;
                }
            }
        }
    }

    /// <summary>
    /// Monitors player distance and wakes the enemy if conditions are met.
    /// Applies movement locks and checks for crouch avoidance.
    /// </summary>
    private void Update()
    {
        if (_waking) return;
        if (player == null) return;

        if (lockMovementWhileSleeping)
            ApplySleepLock();

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > wakeDistance) return;

        if (ignoreWakeIfCrouched && movementSystem != null && movementSystem.IsCrouching)
            return;

        StartCoroutine(WakeAndSwap());
    }

    /// <summary>
    /// Handles the wake sequence including animation, delayed spawn, and battle component management.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator WakeAndSwap()
    {
        _waking = true;

        // Wake animation (optional)
        if (animator != null)
        {
            if (!string.IsNullOrEmpty(sleepingBool))
                animator.SetBool(sleepingBool, false);

            if (!string.IsNullOrEmpty(wakeTrigger))
                animator.SetTrigger(wakeTrigger);
        }

        if (wakeDelaySeconds > 0f)
            yield return new WaitForSeconds(wakeDelaySeconds);

        GameObject chasingObj = SpawnChasing();

        // ✅ PASS PLAYER TARGET TO CHASING ENEMY
        if (chasingObj != null)
        {
            TryInjectPlayerTarget(chasingObj, player);

            // 🔴 DISABLE BATTLE TRIGGERS ON SPAWNED PREFAB
            if (disableBattleTriggersOnSpawned)
                DisableBattleComponentsOnSpawnedObject(chasingObj);
        }

        if (destroySleepingAfterSpawn)
            Destroy(gameObject);
    }

    /// <summary>
    /// Instantiates the chasing enemy prefab at the designated spawn point.
    /// </summary>
    /// <returns>The instantiated chasing GameObject, or null if prefab is not assigned.</returns>
    private GameObject SpawnChasing()
    {
        if (chasingPrefab == null)
        {
            Debug.LogError($"[SleepingEnemy:{name}] chasingPrefab NOT assigned in Inspector.");
            return null;
        }

        Vector3 pos = spawnPoint ? spawnPoint.position : transform.position;
        Quaternion rot = spawnPoint ? spawnPoint.rotation : transform.rotation;

        // If requested, rotate the chasing enemy toward the player
        if (facePlayerOnSpawn && player != null)
        {
            Vector3 directionToPlayer = player.position - pos;
            directionToPlayer.y = 0;
            if (directionToPlayer != Vector3.zero)
            {
                rot = Quaternion.LookRotation(directionToPlayer);
            }
        }

        return Instantiate(chasingPrefab, pos, rot);
    }

    /// <summary>
    /// Applies movement locks to the sleeping enemy, freezing rigidbody and disabling root motion.
    /// </summary>
    private void ApplySleepLock()
    {
        // Root motion OFF
        if (animator != null)
            animator.applyRootMotion = false;

        // Rigidbody freeze
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            _rb.constraints = RigidbodyConstraints.FreezeAll;
        }
    }

    /// <summary>
    /// 🔴🔴🔴 DISABLES ALL BATTLE COMPONENTS IMMEDIATELY IN AWAKE 🔴🔴🔴
    /// Searches for battle-related components using type name patterns and disables them.
    /// </summary>
    private void DisableBattleComponentsImmediately()
    {
        var allComponents = GetComponentsInChildren<MonoBehaviour>(true);
        List<Behaviour> foundBehaviours = new List<Behaviour>();

        foreach (var component in allComponents)
        {
            if (component == null) continue;

            string typeName = component.GetType().Name;
            bool isBattleComponent = false;

            // Check if it's a battle trigger type
            foreach (var battleType in battleTriggerTypes)
            {
                if (typeName.Contains(battleType, StringComparison.OrdinalIgnoreCase))
                {
                    isBattleComponent = true;
                    break;
                }
            }

            // Also check for common interfaces or base classes
            if (!isBattleComponent)
            {
                var type = component.GetType();
                if (type.Name.Contains("Combat") || type.Name.Contains("Battle") ||
                    type.Name.Contains("Fight") || type.Name.Contains("Attack"))
                {
                    isBattleComponent = true;
                }
            }

            if (isBattleComponent && component is Behaviour behaviour)
            {
                behaviour.enabled = false;
                foundBehaviours.Add(behaviour);
                Debug.Log($"[SleepingEnemy] DISABLED {typeName} on {gameObject.name}", this);
            }
        }

        _foundBattleBehaviours = foundBehaviours.ToArray();

        // 🔴 DISABLE ALL TRIGGER COLLIDERS FOR ADDITIONAL SAFETY
        DisableAllTriggerColliders();
    }

    /// <summary>
    /// Disables all trigger colliders for extra safety to prevent accidental activation.
    /// </summary>
    private void DisableAllTriggerColliders()
    {
        var colliders = GetComponentsInChildren<Collider>(true);
        foreach (var collider in colliders)
        {
            if (collider != null && collider.isTrigger)
            {
                collider.enabled = false;
                Debug.Log($"[SleepingEnemy] Disabled trigger collider: {collider.name}", this);
            }
        }
    }

    /// <summary>
    /// Disables battle components on the spawned prefab object.
    /// </summary>
    /// <param name="spawnedObject">The GameObject that was instantiated from the chasing prefab.</param>
    private void DisableBattleComponentsOnSpawnedObject(GameObject spawnedObject)
    {
        var allComponents = spawnedObject.GetComponentsInChildren<MonoBehaviour>(true);

        foreach (var component in allComponents)
        {
            if (component == null) continue;

            string typeName = component.GetType().Name;

            foreach (var battleType in battleTriggerTypes)
            {
                if (typeName.Contains(battleType, StringComparison.OrdinalIgnoreCase))
                {
                    if (component is Behaviour behaviour)
                    {
                        behaviour.enabled = false;
                        Debug.Log($"[SleepingEnemy] Disabled {typeName} on spawned {spawnedObject.name}", spawnedObject);
                    }
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Attempts to inject the player target into the chasing enemy's components.
    /// Uses reflection to find and call appropriate methods, fields, or properties.
    /// </summary>
    /// <param name="chasingObj">The spawned chasing GameObject.</param>
    /// <param name="playerTf">The player's Transform reference.</param>
    private void TryInjectPlayerTarget(GameObject chasingObj, Transform playerTf)
    {
        if (playerTf == null) return;

        string[] methodNames = { "SetPlayerTarget", "SetTarget", "SetPlayer", "AssignTarget", "InitTarget", "SetPlayerTransform" };
        var behaviours = chasingObj.GetComponentsInChildren<MonoBehaviour>(true);

        foreach (var mb in behaviours)
        {
            if (mb == null) continue;
            var t = mb.GetType();

            foreach (var mn in methodNames)
            {
                var m = t.GetMethod(mn, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (m == null) continue;

                var pars = m.GetParameters();
                if (pars.Length == 1 && pars[0].ParameterType == typeof(Transform))
                {
                    m.Invoke(mb, new object[] { playerTf });
                    return;
                }
                if (pars.Length == 1 && pars[0].ParameterType == typeof(GameObject))
                {
                    m.Invoke(mb, new object[] { playerTf.gameObject });
                    return;
                }
            }
        }

        string[] names = { "player", "Player", "target", "Target", "playerTransform", "PlayerTransform", "targetTransform", "TargetTransform" };

        foreach (var mb in behaviours)
        {
            if (mb == null) continue;
            var t = mb.GetType();

            foreach (var n in names)
            {
                var f = t.GetField(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null)
                {
                    if (f.FieldType == typeof(Transform))
                    {
                        f.SetValue(mb, playerTf);
                        return;
                    }
                    if (f.FieldType == typeof(GameObject))
                    {
                        f.SetValue(mb, playerTf.gameObject);
                        return;
                    }
                }

                var p = t.GetProperty(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null && p.CanWrite)
                {
                    if (p.PropertyType == typeof(Transform))
                    {
                        p.SetValue(mb, playerTf);
                        return;
                    }
                    if (p.PropertyType == typeof(GameObject))
                    {
                        p.SetValue(mb, playerTf.gameObject);
                        return;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Draws the wake distance sphere in the Unity editor when the GameObject is selected.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, wakeDistance);
    }
}