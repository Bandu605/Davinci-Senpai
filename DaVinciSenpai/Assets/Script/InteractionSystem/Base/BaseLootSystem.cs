// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/BaseLootSystem.cs
// Version: betha 1.0.1
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Base component for handling loot dropping functionality
/// </summary>
public class BaseLootSystem : MonoBehaviour, ILootable
{
    [Header("Loot Configuration")]
    [SerializeField] protected LootTable lootTable;

    [Header("Drop Zone Settings")]
    [SerializeField] protected DropZone dropZone = new DropZone();

    [Header("Visual Effects")]
    [SerializeField] protected GameObject dropEffect;
    [SerializeField] protected AudioClip dropSound;

    [Header("Debug")]
    [SerializeField] protected bool showDropGizmos = true;

    protected bool lootDropped = false;

    /// <summary>
    /// Initializes the loot system
    /// </summary>
    protected virtual void Start()
    {
        Debug.Log($"🎲 LootSystem initialized: {gameObject.name}");

        if (lootTable == null)
        {
            Debug.LogWarning($"⚠️ No LootTable assigned to {gameObject.name}");
        }
        else
        {
            Debug.Log($"✅ LootTable assigned: {lootTable.name} with {lootTable.lootItems.Count} items");
        }
    }

    /// <summary>
    /// Main method to drop loot - called by external systems
    /// </summary>
    public virtual void DropLoot()
    {
        if (lootDropped || lootTable == null)
        {
            Debug.LogWarning($"⚠️ Loot already dropped or no loot table: {gameObject.name}");
            return;
        }

        List<GameObject> itemsToDrop = lootTable.GenerateLoot();

        if (itemsToDrop.Count == 0)
        {
            Debug.Log($"🎲 No items to drop from {gameObject.name}");
            return;
        }

        Debug.Log($"🎁 Dropping {itemsToDrop.Count} items from {gameObject.name}");

        // Instantiate and position each dropped item
        foreach (var itemPrefab in itemsToDrop)
        {
            if (itemPrefab != null)
            {
                DropSingleItem(itemPrefab);
            }
        }

        // Play effects
        PlayDropEffects();

        lootDropped = true;
        OnLootDropped();
    }

    /// <summary>
    /// Handles dropping a single item instance
    /// </summary>
    protected virtual void DropSingleItem(GameObject itemPrefab)
    {
        Vector3 dropPosition = dropZone.GetDropPosition(transform);

        // Raycast to find proper ground position
        if (Physics.Raycast(dropPosition + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 10f))
        {
            dropPosition = hit.point + Vector3.up * 0.1f; // Slightly above ground
        }

        GameObject droppedItem = Instantiate(itemPrefab, dropPosition, Quaternion.identity);

        // Add random rotation for visual variety
        droppedItem.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        // Add slight physics impulse for more natural drop
        Rigidbody rb = droppedItem.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Vector3 randomForce = new Vector3(
                Random.Range(-2f, 2f),
                Random.Range(5f, 8f),
                Random.Range(-2f, 2f)
            );
            rb.AddForce(randomForce, ForceMode.Impulse);
        }

        Debug.Log($"📦 Dropped: {itemPrefab.name} at {dropPosition}");
    }

    /// <summary>
    /// Plays visual and audio effects when loot drops
    /// </summary>
    protected virtual void PlayDropEffects()
    {
        // Visual effect
        if (dropEffect != null)
        {
            Instantiate(dropEffect, transform.position + dropZone.centerOffset, Quaternion.identity);
        }

        // Audio effect
        if (dropSound != null)
        {
            AudioSource.PlayClipAtPoint(dropSound, transform.position);
        }
    }

    /// <summary>
    /// Called after loot has been successfully dropped
    /// </summary>
    protected virtual void OnLootDropped()
    {
        Debug.Log($"✅ Loot dropped successfully from {gameObject.name}");
    }

    // ILootable interface implementation
    public LootTable GetLootTable() => lootTable;
    public DropZone GetDropZone() => dropZone;

    /// <summary>
    /// Force drop loot (for testing and external triggers)
    /// </summary>
    [ContextMenu("Test Drop Loot")]
    public void TestDropLoot()
    {
        DropLoot();
    }

    /// <summary>
    /// Debug visualization
    /// </summary>
    protected virtual void OnDrawGizmosSelected()
    {
        if (!showDropGizmos) return;

        Gizmos.color = Color.yellow;
        Vector3 center = transform.position + dropZone.centerOffset;

        if (dropZone.useCircleDistribution)
        {
            Gizmos.DrawWireSphere(center, dropZone.dropRadius);
        }
        else
        {
            Gizmos.DrawWireCube(center, Vector3.one * dropZone.dropRadius * 2f);
        }

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, 0.2f);
    }
}