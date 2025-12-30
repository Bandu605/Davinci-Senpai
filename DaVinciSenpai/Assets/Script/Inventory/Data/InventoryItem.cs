// -----------------------------------------------------------------------------------------
// File: Script/Inventory/Data/InventoryItem.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Represents a single item in the player's inventory with comprehensive properties for
/// gameplay mechanics, UI display, equipment management, and save system integration.
/// </summary>
[System.Serializable]
public class InventoryItem
{
    [Header("Basic Information")]
    public string itemName;
    public int itemID;
    public Sprite itemIcon;
    public string uniqueID;
    public string itemDescription;

    [Header("Item Properties")]
    public ItemRarity rarity = ItemRarity.Common;
    public int requiredLevel = 1;
    public bool isQuestItem = false;

    [Header("Equipment Properties")]
    public EquipmentSlot equipSlot = EquipmentSlot.None;

    [FormerlySerializedAs("CharacterSlot")]
    [FormerlySerializedAs("CharacterSlots")]
    public CharacterSlot characterSlot = CharacterSlot.None;
    public bool isEquipped = false;

    [Header("Simplified Stat Modifiers")]
    public int hpModifier = 0;
    public int agiModifier = 0;
    public int strModifier = 0;
    public int magModifier = 0;
    public int accModifier = 0;

    [Header("Stack and Quantity")]
    public int maxStackSize = 1;
    public int currentStack = 1;

    [Header("Costs and Value")]
    public int goldValue = 0;
    public int craftingCost = 0;
    public string craftingRecipeID = "";

    [Header("Usability")]
    public bool isUsable = false;
    public bool isConsumable = false;
    public float useCooldown = 0f;
    public string useEffectID = "";

    [Header("Visual Display")]
    public Color itemColor = Color.white;
    public string customTooltip = "";

    [Header("Save System")]
    public string saveKey = "";
    public bool persistAcrossSaves = true;

    /// <summary>
    /// Basic constructor for creating an InventoryItem with essential properties.
    /// Automatically generates unique identifiers and determines equipment slot.
    /// </summary>
    /// <param name="name">The display name of the item.</param>
    /// <param name="id">The numeric identifier of the item.</param>
    /// <param name="icon">The sprite icon for UI display.</param>
    /// <param name="description">The description text for tooltips.</param>
    public InventoryItem(string name, int id, Sprite icon = null, string description = "")
    {
        itemName = name;
        itemID = id;
        itemIcon = icon;
        itemDescription = description;
        uniqueID = System.Guid.NewGuid().ToString();
        equipSlot = ItemIDSystem.GetEquipmentSlot(id);
        saveKey = $"item_{id}_{System.DateTime.Now.Ticks}";
        itemColor = GetRarityColor();
    }

    /// <summary>
    /// Extended constructor with stat modifiers and rarity for equipment items.
    /// </summary>
    /// <param name="name">The display name of the item.</param>
    /// <param name="id">The numeric identifier of the item.</param>
    /// <param name="icon">The sprite icon for UI display.</param>
    /// <param name="description">The description text for tooltips.</param>
    /// <param name="hp">Health stat modifier value.</param>
    /// <param name="agility">Agility stat modifier value.</param>
    /// <param name="strength">Strength stat modifier value.</param>
    /// <param name="magic">Magic stat modifier value.</param>
    /// <param name="accuracy">Accuracy stat modifier value.</param>
    /// <param name="itemRarity">The rarity level of the item.</param>
    public InventoryItem(string name, int id, Sprite icon, string description,
                        int hp = 0, int agility = 0, int strength = 0,
                        int magic = 0, int accuracy = 0,
                        ItemRarity itemRarity = ItemRarity.Common)
    {
        itemName = name;
        itemID = id;
        itemIcon = icon;
        itemDescription = description;
        hpModifier = hp;
        agiModifier = agility;
        strModifier = strength;
        magModifier = magic;
        accModifier = accuracy;
        rarity = itemRarity;
        uniqueID = System.Guid.NewGuid().ToString();
        equipSlot = ItemIDSystem.GetEquipmentSlot(id);
        saveKey = $"item_{id}_{System.DateTime.Now.Ticks}";
        itemColor = GetRarityColor();
    }

    /// <summary>
    /// Copy constructor for creating duplicate instances of InventoryItem.
    /// </summary>
    /// <param name="original">The original InventoryItem to copy from.</param>
    public InventoryItem(InventoryItem original)
    {
        itemName = original.itemName;
        itemID = original.itemID;
        itemIcon = original.itemIcon;
        itemDescription = original.itemDescription;
        hpModifier = original.hpModifier;
        agiModifier = original.agiModifier;
        strModifier = original.strModifier;
        magModifier = original.magModifier;
        accModifier = original.accModifier;
        rarity = original.rarity;
        requiredLevel = original.requiredLevel;
        isQuestItem = original.isQuestItem;
        equipSlot = original.equipSlot;
        characterSlot = original.characterSlot;
        isEquipped = original.isEquipped;
        maxStackSize = original.maxStackSize;
        currentStack = original.currentStack;
        goldValue = original.goldValue;
        craftingCost = original.craftingCost;
        craftingRecipeID = original.craftingRecipeID;
        isUsable = original.isUsable;
        isConsumable = original.isConsumable;
        useCooldown = original.useCooldown;
        useEffectID = original.useEffectID;
        itemColor = original.itemColor;
        customTooltip = original.customTooltip;
        saveKey = original.saveKey;
        persistAcrossSaves = original.persistAcrossSaves;
        uniqueID = System.Guid.NewGuid().ToString();
    }

    /// <summary>
    /// Creates a deep copy clone of this InventoryItem.
    /// </summary>
    /// <returns>A new InventoryItem instance with identical properties.</returns>
    public InventoryItem Clone()
    {
        return new InventoryItem(this);
    }

    /// <summary>
    /// Checks if the item has any non-zero stat modifiers.
    /// </summary>
    /// <returns>True if any stat modifier is not zero, false otherwise.</returns>
    public bool HasStatModifiers()
    {
        return hpModifier != 0 || agiModifier != 0 || strModifier != 0 ||
               magModifier != 0 || accModifier != 0;
    }

    /// <summary>
    /// Determines whether stat modifiers should be displayed in UI tooltips.
    /// Includes debugging logs for development purposes.
    /// </summary>
    /// <returns>True if stats should be shown, false otherwise.</returns>
    public bool ShouldShowStats()
    {
        bool hasStats = HasStatModifiers();
        if (hasStats)
        {
            Debug.Log($"🔍 {itemName} HasStatModifiers: {hasStats}");
            Debug.Log($"   - HP: {hpModifier}, AGI: {agiModifier}, STR: {strModifier}, MAG: {magModifier}, ACC: {accModifier}");
            Debug.Log($"   - IsEquippable: {IsEquippable()}");
            Debug.Log($"   - Category: {GetItemCategory()}");
        }
        return hasStats;
    }

    /// <summary>
    /// Checks if the item can be equipped to a character slot.
    /// </summary>
    /// <returns>True if the item has a valid equipment slot, false otherwise.</returns>
    public bool IsEquippable()
    {
        return equipSlot != EquipmentSlot.None;
    }

    /// <summary>
    /// Checks if the item is currently equipped to a specific character slot.
    /// </summary>
    /// <param name="slot">The CharacterSlot to check against.</param>
    /// <returns>True if the item is equipped to the specified slot, false otherwise.</returns>
    public bool IsEquippedTo(CharacterSlot slot)
    {
        return isEquipped && characterSlot == slot;
    }

    /// <summary>
    /// Gets the category name of the item based on its ID.
    /// </summary>
    /// <returns>The category name as defined in ItemIDSystem.</returns>
    public string GetItemCategory()
    {
        return ItemIDSystem.GetCategoryName(itemID);
    }

    /// <summary>
    /// Gets the subcategory name of the item based on its ID.
    /// </summary>
    /// <returns>The subcategory name as defined in ItemIDSystem.</returns>
    public string GetItemSubcategory()
    {
        return ItemIDSystem.GetSubcategoryName(itemID);
    }

    /// <summary>
    /// Gets the color associated with the item's rarity level.
    /// </summary>
    /// <returns>Color corresponding to the item's rarity.</returns>
    public Color GetRarityColor()
    {
        return rarity switch
        {
            ItemRarity.Common => Color.white,
            ItemRarity.Uncommon => Color.green,
            ItemRarity.Rare => Color.blue,
            ItemRarity.Epic => new Color(0.5f, 0f, 0.5f),
            ItemRarity.Legendary => new Color(1f, 0.5f, 0f),
            _ => Color.white
        };
    }

    /// <summary>
    /// Gets the hexadecimal color code for the item's rarity color.
    /// </summary>
    /// <returns>HTML color code string for UI styling.</returns>
    public string GetRarityColorHex()
    {
        Color color = GetRarityColor();
        return $"#{ColorUtility.ToHtmlStringRGB(color)}";
    }

    /// <summary>
    /// Logs comprehensive debug information about the item's properties to the console.
    /// </summary>
    public void DebugItemStats()
    {
        Debug.Log($"🔍 DEBUG ITEM: {itemName} (ID: {itemID})");
        Debug.Log($"   - UniqueID: {uniqueID}");
        Debug.Log($"   - SaveKey: {saveKey}");
        Debug.Log($"   - Rarity: {rarity}");
        Debug.Log($"   - Description: {itemDescription}");
        Debug.Log($"   - Equipment Slot: {equipSlot}");
        Debug.Log($"   - Required Level: {requiredLevel}");
        Debug.Log($"   - Quest Item: {isQuestItem}");
        Debug.Log($"   - Is Equipped: {isEquipped}");
        Debug.Log($"   - Equipped To: {characterSlot}");
        Debug.Log($"   - Should Show Stats: {ShouldShowStats()}");
        Debug.Log($"   - Simplified Stat Modifiers:");
        Debug.Log($"     HP: {hpModifier}, AGI: {agiModifier}, STR: {strModifier}, MAG: {magModifier}, ACC: {accModifier}");
        Debug.Log($"   - Stack: {currentStack}/{maxStackSize}");
        Debug.Log($"   - Gold Value: {goldValue}");
        Debug.Log($"   - Is Usable: {isUsable}");
        Debug.Log($"   - Is Consumable: {isConsumable}");
    }

    /// <summary>
    /// Determines if this item can be stacked with another item.
    /// </summary>
    /// <param name="other">The other InventoryItem to compare with.</param>
    /// <returns>True if items can be stacked, false otherwise.</returns>
    public bool CanStackWith(InventoryItem other)
    {
        if (other == null) return false;
        return itemID == other.itemID &&
               maxStackSize > 1 &&
               currentStack < maxStackSize;
    }

    /// <summary>
    /// Attempts to add items to the current stack.
    /// </summary>
    /// <param name="amount">The number of items to add to the stack.</param>
    /// <returns>True if addition was successful, false if stack would exceed maximum.</returns>
    public bool AddToStack(int amount = 1)
    {
        if (currentStack + amount <= maxStackSize)
        {
            currentStack += amount;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Attempts to remove items from the current stack.
    /// </summary>
    /// <param name="amount">The number of items to remove from the stack.</param>
    /// <returns>True if removal was successful, false if insufficient items in stack.</returns>
    public bool RemoveFromStack(int amount = 1)
    {
        if (currentStack >= amount)
        {
            currentStack -= amount;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Checks if the current stack has reached its maximum capacity.
    /// </summary>
    /// <returns>True if stack is full, false otherwise.</returns>
    public bool IsStackFull()
    {
        return currentStack >= maxStackSize;
    }

    /// <summary>
    /// Checks if the current stack is empty.
    /// </summary>
    /// <returns>True if stack is empty, false otherwise.</returns>
    public bool IsStackEmpty()
    {
        return currentStack <= 0;
    }

    /// <summary>
    /// Resets the item's equipped state to unequipped.
    /// </summary>
    public void ResetEquipState()
    {
        isEquipped = false;
        characterSlot = CharacterSlot.None;
    }

    /// <summary>
    /// Serializes the item's save-relevant data to JSON format.
    /// </summary>
    /// <returns>JSON string containing item save data.</returns>
    public string GetSaveData()
    {
        return JsonUtility.ToJson(new ItemSaveData(this), true);
    }

    /// <summary>
    /// Deserializes item data from JSON and applies it to this instance.
    /// </summary>
    /// <param name="json">JSON string containing item save data.</param>
    public void LoadFromSaveData(string json)
    {
        ItemSaveData data = JsonUtility.FromJson<ItemSaveData>(json);
        if (data != null)
        {
            ApplySaveData(data);
        }
    }

    /// <summary>
    /// Applies saved data to this InventoryItem instance.
    /// </summary>
    /// <param name="data">The ItemSaveData to apply.</param>
    private void ApplySaveData(ItemSaveData data)
    {
        itemName = data.itemName;
        itemID = data.itemID;
        itemDescription = data.itemDescription;
        hpModifier = data.hpModifier;
        agiModifier = data.agiModifier;
        strModifier = data.strModifier;
        magModifier = data.magModifier;
        accModifier = data.accModifier;
        rarity = data.rarity;
        requiredLevel = data.requiredLevel;
        isQuestItem = data.isQuestItem;
        equipSlot = data.equipSlot;
        characterSlot = data.characterSlot;
        isEquipped = data.isEquipped;
        maxStackSize = data.maxStackSize;
        currentStack = data.currentStack;
        goldValue = data.goldValue;
        uniqueID = string.IsNullOrEmpty(data.uniqueID) ? System.Guid.NewGuid().ToString() : data.uniqueID;
        saveKey = string.IsNullOrEmpty(data.saveKey) ? $"item_{itemID}_{System.DateTime.Now.Ticks}" : data.saveKey;
    }

    /// <summary>
    /// Nested class for serializing InventoryItem data for save/load operations.
    /// </summary>
    [System.Serializable]
    private class ItemSaveData
    {
        public string itemName;
        public int itemID;
        public string itemDescription;
        public int hpModifier;
        public int agiModifier;
        public int strModifier;
        public int magModifier;
        public int accModifier;
        public ItemRarity rarity;
        public int requiredLevel;
        public bool isQuestItem;
        public EquipmentSlot equipSlot;
        public CharacterSlot characterSlot;
        public bool isEquipped;
        public int maxStackSize;
        public int currentStack;
        public int goldValue;
        public string uniqueID;
        public string saveKey;

        public ItemSaveData(InventoryItem item)
        {
            itemName = item.itemName;
            itemID = item.itemID;
            itemDescription = item.itemDescription;
            hpModifier = item.hpModifier;
            agiModifier = item.agiModifier;
            strModifier = item.strModifier;
            magModifier = item.magModifier;
            accModifier = item.accModifier;
            rarity = item.rarity;
            requiredLevel = item.requiredLevel;
            isQuestItem = item.isQuestItem;
            equipSlot = item.equipSlot;
            characterSlot = item.characterSlot;
            isEquipped = item.isEquipped;
            maxStackSize = item.maxStackSize;
            currentStack = item.currentStack;
            goldValue = item.goldValue;
            uniqueID = item.uniqueID;
            saveKey = item.saveKey;
        }
    }

    /// <summary>
    /// Generates a new unique identifier for the item (ContextMenu method).
    /// </summary>
    [ContextMenu("Generate New UniqueID")]
    public void GenerateNewUniqueID()
    {
        uniqueID = System.Guid.NewGuid().ToString();
        Debug.Log($"🔑 New UniqueID generated for {itemName}: {uniqueID}");
    }

    /// <summary>
    /// Generates a new save key for the item (ContextMenu method).
    /// </summary>
    [ContextMenu("Generate New SaveKey")]
    public void GenerateNewSaveKey()
    {
        saveKey = $"item_{itemID}_{System.DateTime.Now.Ticks}";
        Debug.Log($"🔑 New SaveKey generated for {itemName}: {saveKey}");
    }

    /// <summary>
    /// Checks if the item is valid for saving based on its properties.
    /// </summary>
    /// <returns>True if the item should be saved, false otherwise.</returns>
    public bool IsValidForSave()
    {
        return !string.IsNullOrEmpty(uniqueID) && persistAcrossSaves;
    }

    /// <summary>
    /// Generates formatted tooltip text for UI display.
    /// </summary>
    /// <returns>HTML-formatted string with item information for tooltips.</returns>
    public string GetTooltipText()
    {
        if (!string.IsNullOrEmpty(customTooltip))
            return customTooltip;

        string tooltip = $"<b><color={GetRarityColorHex()}>{itemName}</color></b>\n";
        tooltip += $"{itemDescription}\n\n";

        if (HasStatModifiers())
        {
            tooltip += "<b>Statistics:</b>\n";
            if (hpModifier != 0) tooltip += $"Health: {(hpModifier > 0 ? "+" : "")}{hpModifier}\n";
            if (agiModifier != 0) tooltip += $"Agility: {(agiModifier > 0 ? "+" : "")}{agiModifier}\n";
            if (strModifier != 0) tooltip += $"Strength: {(strModifier > 0 ? "+" : "")}{strModifier}\n";
            if (magModifier != 0) tooltip += $"Magic: {(magModifier > 0 ? "+" : "")}{magModifier}\n";
            if (accModifier != 0) tooltip += $"Accuracy: {(accModifier > 0 ? "+" : "")}{accModifier}\n";
            tooltip += "\n";
        }

        tooltip += $"<b>Rarity:</b> {rarity}\n";
        tooltip += $"<b>Required Level:</b> {requiredLevel}\n";
        if (goldValue > 0) tooltip += $"<b>Value:</b> {goldValue} gold\n";
        if (isQuestItem) tooltip += "<color=yellow>★ Quest Item ★</color>\n";

        return tooltip;
    }
}