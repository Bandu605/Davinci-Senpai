// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/LootTable.cs
// Version: betha 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Configurable loot table for defining droppable items with probabilities
/// </summary>
[CreateAssetMenu(fileName = "NewLootTable", menuName = "Game/Loot Table")]
public class LootTable : ScriptableObject
{
	[System.Serializable]
	public class LootItem
	{
		public GameObject itemPrefab;
		[Range(0, 100)]
		public float dropChance = 100f;
		public int minQuantity = 1;
		public int maxQuantity = 1;
		public bool guaranteed = false;
	}

	[Header("Loot Configuration")]
	public List<LootItem> lootItems = new List<LootItem>();

	[Header("Drop Settings")]
	public int minDrops = 1;
	public int maxDrops = 3;
	public bool useWeightedSystem = false;

	/// <summary>
	/// Generates a list of items to drop based on probabilities
	/// </summary>
	public List<GameObject> GenerateLoot()
	{
		List<GameObject> droppedItems = new List<GameObject>();
		List<LootItem> availableItems = new List<LootItem>(lootItems);

		// Add guaranteed items first
		foreach (var lootItem in availableItems.ToArray())
		{
			if (lootItem.guaranteed)
			{
				int quantity = Random.Range(lootItem.minQuantity, lootItem.maxQuantity + 1);
				for (int i = 0; i < quantity; i++)
				{
					droppedItems.Add(lootItem.itemPrefab);
				}
				availableItems.Remove(lootItem);
			}
		}

		// Calculate number of random drops
		int randomDrops = Random.Range(minDrops, maxDrops + 1);

		// Drop random items based on probability
		for (int i = 0; i < randomDrops && availableItems.Count > 0; i++)
		{
			LootItem selectedItem = SelectRandomItem(availableItems);
			if (selectedItem != null)
			{
				droppedItems.Add(selectedItem.itemPrefab);

				// Remove item if it shouldn't drop multiple times
				if (selectedItem.maxQuantity <= 1)
				{
					availableItems.Remove(selectedItem);
				}
			}
		}

		Debug.Log($"🎲 Generated {droppedItems.Count} items from loot table");
		return droppedItems;
	}

	private LootItem SelectRandomItem(List<LootItem> items)
	{
		if (useWeightedSystem)
		{
			return SelectWeightedItem(items);
		}
		else
		{
			return SelectProbabilityItem(items);
		}
	}

	private LootItem SelectWeightedItem(List<LootItem> items)
	{
		float totalWeight = 0f;
		foreach (var item in items)
		{
			totalWeight += item.dropChance;
		}

		float randomValue = Random.Range(0f, totalWeight);
		float currentWeight = 0f;

		foreach (var item in items)
		{
			currentWeight += item.dropChance;
			if (randomValue <= currentWeight)
			{
				return item;
			}
		}

		return items.Count > 0 ? items[0] : null;
	}

	private LootItem SelectProbabilityItem(List<LootItem> items)
	{
		List<LootItem> eligibleItems = new List<LootItem>();

		foreach (var item in items)
		{
			if (Random.Range(0f, 100f) <= item.dropChance)
			{
				eligibleItems.Add(item);
			}
		}

		return eligibleItems.Count > 0 ?
			eligibleItems[Random.Range(0, eligibleItems.Count)] : null;
	}
}