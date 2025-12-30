// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/ItemSlotComponent.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UI;

public class ItemSlotComponent : MonoBehaviour
{
	[Header("UI References")]
	public Image icon;
	public Text itemName;
	public Text itemCount;

	private InventoryItem currentItem;

	public void Setup(InventoryItem item)
	{
		currentItem = item;

		if (icon != null && item.itemIcon != null)
			icon.sprite = item.itemIcon;

		if (itemName != null)
			itemName.text = item.itemName;

		if (itemCount != null)
			itemCount.text = "1"; // O la quantità appropriata
	}

	public void OnClick()
	{
		// Gestisci il click sull'item
		Debug.Log($"Clicked on: {currentItem.itemName}");
	}
}