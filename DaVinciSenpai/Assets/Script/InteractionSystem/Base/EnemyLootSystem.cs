// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/EnemyLootSystem.cs
// Version: betha 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Loot system specifically for enemies - triggers on death
/// </summary>
public class EnemyLootSystem : BaseLootSystem
{
    private bool isDead = false;

    /// <summary>
    /// Manual trigger for enemy death (call this from your health system)
    /// </summary>
    public void ManualTriggerDeath()
    {
        if (!isDead && !lootDropped)
        {
            Debug.Log($"💀 Enemy died - dropping loot: {gameObject.name}");
            HandleDeath();
        }
    }

    /// <summary>
    /// Manual trigger with custom position
    /// </summary>
    public void ManualTriggerDeath(Vector3 deathPosition)
    {
        if (!isDead && !lootDropped)
        {
            Debug.Log($"💀 Enemy died at position {deathPosition} - dropping loot: {gameObject.name}");

            // Opzionale: override della posizione di drop
            transform.position = deathPosition;
            HandleDeath();
        }
    }

    private void HandleDeath()
    {
        isDead = true;
        DropLoot();
    }

    /// <summary>
    /// Called after loot has been successfully dropped
    /// </summary>
    protected override void OnLootDropped()
    {
        base.OnLootDropped();
        Debug.Log($"✅ Enemy loot dropped successfully: {gameObject.name}");
    }

    /// <summary>
    /// Update per testing
    /// </summary>
    private void Update()
    {
        // Debug input per test manuale
        if (Input.GetKeyDown(KeyCode.L) && gameObject.CompareTag("Enemy"))
        {
            Debug.Log("🧪 Manual loot drop triggered by L key");
            ManualTriggerDeath();
        }
    }

    /// <summary>
    /// Debug method to show current enemy loot state
    /// </summary>
    [ContextMenu("Debug Enemy Loot State")]
    public void DebugEnemyLootState()
    {
        Debug.Log($"=== 🎯 ENEMY LOOT DEBUG: {gameObject.name} ===");
        Debug.Log($"Is Dead: {isDead}");
        Debug.Log($"Loot Dropped: {lootDropped}");
        Debug.Log($"Has Loot Table: {lootTable != null}");

        if (lootTable != null)
        {
            Debug.Log($"Loot Table Items: {lootTable.lootItems.Count}");
        }
    }
}