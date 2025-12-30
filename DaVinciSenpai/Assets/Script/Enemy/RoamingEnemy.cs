// -----------------------------------------------------------------------------------------
// File: Script/Enemy/RoamingEnemy.cs
// Version: betha 1.1.1
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class RoamingEnemy : MonoBehaviour
{
    [Header("Battle Configuration")]
    public List<EnemyCharacter> enemyParty;

    [Header("Trigger Settings")]
    public float triggerRadius = 5f;

    public bool autoTriggerOnPlayerEnter = true;

    [Header("State")]
    public bool battleStarted = false;

    public SphereCollider TriggerZone { get; private set; }

    private bool _alreadyTriggered = false;

    private void Awake()
    {
        TriggerZone = GetComponent<SphereCollider>();
        if (TriggerZone != null)
        {
            TriggerZone.isTrigger = true;
            TriggerZone.radius = triggerRadius;
        }
    }

    private void Update()
    {
        // ✅ blocca qualsiasi trigger se una battle sta partendo o è attiva
        if (EnemyBattleCoordinator.Instance != null)
        {
            if (EnemyBattleCoordinator.Instance.BattleStarting || EnemyBattleCoordinator.Instance.BattleActive)
                return;
        }

        if (battleStarted && !_alreadyTriggered)
        {
            _alreadyTriggered = true;
            TriggerBattle();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!autoTriggerOnPlayerEnter) return;

        // ✅ blocca se battle sta partendo o è attiva
        if (EnemyBattleCoordinator.Instance != null)
        {
            if (EnemyBattleCoordinator.Instance.BattleStarting || EnemyBattleCoordinator.Instance.BattleActive)
                return;
        }

        if (!_alreadyTriggered && !battleStarted && other.CompareTag("Player"))
        {
            Debug.Log($"Player entered trigger zone for {gameObject.name}. Battle flag set.");
            battleStarted = true;
        }
    }

    private void TriggerBattle()
    {
        Debug.Log($"Starting battle sequence for {gameObject.name}!");
        BattleMusicController.Instance?.StartBattleMusic();

        // ✅ lock globale battle
        if (EnemyBattleCoordinator.Instance != null)
        {
            EnemyBattleCoordinator.Instance.TriggerBattle();     // setta BattleStarting=true + event
            EnemyBattleCoordinator.Instance.MarkBattleEntered(); // BattleActive=true
        }

        if (TemporarySceneManager.Instance != null)
        {
            TemporarySceneManager.Instance.StartBattle(enemyParty);

            // Deactivate this roaming enemy so it doesn't trigger again
            gameObject.SetActive(false);
        }
        else
        {
            Debug.LogError("TemporarySceneManager.Instance not found! Cannot start battle.");

            // Reset flags so we don't spam and we can retrigger later
            battleStarted = false;
            _alreadyTriggered = false;

            if (EnemyBattleCoordinator.Instance != null)
                EnemyBattleCoordinator.Instance.MarkBattleEnded();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1, 0, 0, 0.3f);
        Gizmos.DrawSphere(transform.position, triggerRadius);
    }
}
