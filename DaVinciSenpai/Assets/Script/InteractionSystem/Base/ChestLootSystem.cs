// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/ChestLootSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Loot system for chests - integrates with existing ChestInteractable
/// </summary>
public class ChestLootSystem : BaseLootSystem
{
	private bool chestOpened = false;

	/// <summary>
	/// Call this from ChestInteractable when chest opens
	/// </summary>
	public void OnChestOpened()
	{
		if (!chestOpened && !lootDropped)
		{
			Debug.Log($"🗝️ Chest opened - dropping loot: {gameObject.name}");
			DropLoot();
			chestOpened = true;
		}
		else
		{
			Debug.Log($"⚠️ Chest loot already dropped or chest already opened: {gameObject.name}");
		}
	}

	/// <summary>
	/// Called after loot has been successfully dropped
	/// </summary>
	protected override void OnLootDropped()
	{
		base.OnLootDropped();
		Debug.Log($"✅ Chest loot dropped successfully: {gameObject.name}");
	}

	/// <summary>
	/// Debug method to show current chest loot state
	/// </summary>
	[ContextMenu("Debug Chest Loot State")]
	public void DebugChestLootState()
	{
		Debug.Log($"=== 🎯 CHEST LOOT DEBUG: {gameObject.name} ===");
		Debug.Log($"Chest Opened: {chestOpened}");
		Debug.Log($"Loot Dropped: {lootDropped}");
		Debug.Log($"Has Loot Table: {lootTable != null}");

		if (lootTable != null)
		{
			Debug.Log($"Loot Table Items: {lootTable.lootItems.Count}");
		}
	}
}