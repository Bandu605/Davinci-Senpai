// -----------------------------------------------------------------------------------------
// File: Script/Enemy/BattleCoordinator.cs
// Version: betha 1.1.1
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using System;
using UnityEngine;

public class EnemyBattleCoordinator : MonoBehaviour
{
    public static EnemyBattleCoordinator Instance { get; private set; }

    /// <summary>
    /// True during the period between battle trigger and full battle initialization.
    /// </summary>
    public bool BattleStarting { get; private set; }

    /// <summary>
    /// True while the player is inside the battle scene (until returning to exploration).
    /// Prevents roaming enemies from re-triggering battles while additive scenes are loaded.
    /// </summary>
    public bool BattleActive { get; private set; }

    public event Action OnBattleStarting;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        BattleStarting = false;
        BattleActive = false;
    }

    public void TriggerBattle()
    {
        if (BattleStarting || BattleActive) return;

        BattleStarting = true;
        OnBattleStarting?.Invoke();
    }

    /// <summary>
    /// Call this when the battle scene is effectively entered (or right before loading it).
    /// </summary>
    public void MarkBattleEntered()
    {
        BattleActive = true;
    }

    /// <summary>
    /// Call this when the battle is finished and you're back to exploration.
    /// </summary>
    public void MarkBattleEnded()
    {
        BattleActive = false;
        BattleStarting = false;
    }

    public void ResetBattleState()
    {
        BattleStarting = false;
        // NOT forcing BattleActive false here, because ResetBattleState is often used
        // for "ready for next battle" but you might still be inside battle.
        // BattleEndState will call MarkBattleEnded().
    }
}
