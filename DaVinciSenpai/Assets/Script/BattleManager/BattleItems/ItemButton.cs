// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleItems/ItemButton.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;

/// <summary>
/// UI button component for displaying and interacting with potion items in battle.
/// Supports both standard button clicks and pointer click events.
/// </summary>
[RequireComponent(typeof(Button))]
[RequireComponent(typeof(Image))]
public class ItemButton : MonoBehaviour, IPointerClickHandler
{
    // ============================
    // PUBLIC FIELDS
    // ============================

    /// <summary>
    /// Image component for displaying the item icon
    /// </summary>
    public Image iconImage;

    // ============================
    // PRIVATE FIELDS
    // ============================

    /// <summary>
    /// Reference to the potion item associated with this button
    /// </summary>
    private PotionItem _item;

    /// <summary>
    /// Callback action triggered when button is clicked
    /// </summary>
    private Action<PotionItem> _onClick;

    // ============================
    // INITIALIZATION
    // ============================

    /// <summary>
    /// Sets up the icon image reference if not assigned in inspector
    /// </summary>
    private void Awake()
    {
        // If iconImage wasn't assigned in Inspector, try to get the Image on this object
        if (iconImage == null)
        {
            iconImage = GetComponent<Image>();
        }
    }

    // ============================
    // PUBLIC METHODS
    // ============================

    /// <summary>
    /// Initializes the button with a potion item and click callback
    /// </summary>
    /// <param name="item">PotionItem to display and interact with</param>
    /// <param name="onClick">Callback function triggered on click</param>
    public void Initialize(PotionItem item, Action<PotionItem> onClick)
    {
        _item = item;
        _onClick = onClick;

        if (item == null)
        {
            Debug.LogError("[ItemButton] Initialized with NULL item.");
            return;
        }

        if (iconImage != null)
        {
            if (item.itemIcon != null)
            {
                iconImage.sprite = item.itemIcon;
                // Ensure the sprite is visible (alpha 1)
                Color c = iconImage.color;
                c.a = 1f;
                iconImage.color = c;
            }
            else
            {
                Debug.LogWarning($"[ItemButton] Item '{item.itemName}' has no icon assigned.");
            }
        }
        else
        {
            Debug.LogError("[ItemButton] No Image component found to display icon.");
        }

        Debug.Log($"[ItemButton] Initialized for {item.itemName}");
    }

    // ============================
    // INTERFACE IMPLEMENTATION
    // ============================

    /// <summary>
    /// Handles pointer click events on the button
    /// </summary>
    /// <param name="eventData">Pointer event data</param>
    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log($"[ItemButton] Clicked: {_item?.itemName}");
        _onClick?.Invoke(_item);
    }
}