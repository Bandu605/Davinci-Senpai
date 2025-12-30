// -----------------------------------------------------------------------------------------
// File: Script/Enemy/PassiveEnemy.cs
// Version: betha 1.1.0
// Last Modified By: Ivan, Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Handles interaction behavior for passive enemies that require player initiation to engage in battle.
/// Extends BaseInteractable to provide UI interaction prompts while coordinating with RoamingEnemy 
/// for movement and battle state management.
/// </summary>
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(RoamingEnemy))]
public class PassiveEnemyInteractable : BaseInteractable
{
    [Header("Battle")]
    [SerializeField] private RoamingEnemy roaming;
    [SerializeField] private SphereCollider roamingTrigger;

    [Header("Animator")]
    [SerializeField] private Animator animator;
    [SerializeField] private string isWalking = "IsWalking";
    [SerializeField] private string isRunning = "IsRunning";
    [SerializeField] private string isSleeping = "IsSleeping";

    /// <summary>
    /// Initializes the passive enemy's components and state.
    /// Sets up references to RoamingEnemy and Animator, configures the enemy to only initiate
    /// battle on explicit player interaction (E key press).
    /// </summary>
    protected override void Start()
    {
        base.Start(); // HideUI()

        if (roaming == null) roaming = GetComponent<RoamingEnemy>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        // ✅ Get the CORRECT trigger from the roaming component
        roamingTrigger = roaming != null ? roaming.TriggerZone : null;

        // ✅ CRITICAL: Passive enemy ONLY activates on E press
        if (roaming != null) roaming.autoTriggerOnPlayerEnter = false;

        SetAnim(walking: false, running: false, sleeping: false);
    }

    /// <summary>
    /// Handles player interaction with the passive enemy.
    /// Initiates battle through the EnemyBattleCoordinator and activates the RoamingEnemy's battle state.
    /// </summary>
    public override void Interact()
    {
        if (roaming == null) roaming = GetComponent<RoamingEnemy>();
        if (roaming == null)
        {
            Debug.LogError($"❌ {name}: Missing RoamingEnemy component.");
            return;
        }

        if (EnemyBattleCoordinator.Instance != null)
            EnemyBattleCoordinator.Instance.TriggerBattle();

        roaming.battleStarted = true;
        OnInteract?.Invoke();
    }

    /// <summary>
    /// Updates the animator with the specified movement and state parameters.
    /// Provides centralized control over animation state transitions.
    /// </summary>
    /// <param name="walking">Whether the enemy should be in walking animation state.</param>
    /// <param name="running">Whether the enemy should be in running animation state.</param>
    /// <param name="sleeping">Whether the enemy should be in sleeping animation state.</param>
    private void SetAnim(bool walking, bool running, bool sleeping)
    {
        if (animator == null) return;
        animator.SetBool(isWalking, walking);
        animator.SetBool(isRunning, running);
        animator.SetBool(isSleeping, sleeping);
    }
}