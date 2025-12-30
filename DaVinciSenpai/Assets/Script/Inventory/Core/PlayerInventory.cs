// -----------------------------------------------------------------------------------------
// File: Script/Inventory/Core/PlayerInventory.cs  
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Reflection;

/// <summary>
/// Singleton player inventory system for managing collectible items, equipment, and consumables.
/// Implements comprehensive save/load functionality with WorldPrefabDatabase integration for item reconstruction.
/// Provides event-driven notifications for UI updates and game state synchronization.
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    [Header("Optional: Database for rebuilding item stats/icon from itemID")]
    [SerializeField] private WorldPrefabDatabase worldPrefabDatabase;

    /// <summary>
    /// List of all items currently in the player's inventory.
    /// </summary>
    public List<InventoryItem> items = new List<InventoryItem>();

    /// <summary>
    /// Gets the singleton instance of the PlayerInventory.
    /// </summary>
    public static PlayerInventory Instance { get; private set; }

    /// <summary>
    /// Event triggered when a new item is added to the inventory.
    /// </summary>
    public static System.Action<InventoryItem> OnItemAdded;

    /// <summary>
    /// Event triggered when the inventory contents change (add, remove, modify).
    /// </summary>
    public static System.Action OnInventoryChanged;

    /// <summary>
    /// Event triggered when the inventory UI needs to be refreshed.
    /// </summary>
    public static System.Action OnInventoryUpdated;

    /// <summary>
    /// Initializes the singleton instance with duplicate prevention and persistence.
    /// </summary>
    void Awake()
    {
        Debug.Log("🔧 PlayerInventory.Awake() called");
        if (Instance == null)
        {
            Instance = this;
            Debug.Log("✅ Singleton PlayerInventory created");
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Debug.Log("❌ Singleton duplicate - destroyed");
            Destroy(gameObject);
            return;
        }
    }

    /// <summary>
    /// Completes initialization and loads the WorldPrefabDatabase if not assigned.
    /// </summary>
    void Start()
    {
        Debug.Log($"🎯 PlayerInventory.Start() - Instance: {Instance != null}");
        if (Instance == this)
        {
            Debug.Log("✅ PlayerInventory correctly initialized and ready!");
        }

        // Fallback database load
        if (worldPrefabDatabase == null)
        {
            worldPrefabDatabase = Resources.Load<WorldPrefabDatabase>("WorldPrefabDatabase");
            if (worldPrefabDatabase != null)
                Debug.Log("✅ WorldPrefabDatabase loaded from Resources/WorldPrefabDatabase");
        }
    }

    /// <summary>
    /// Adds an item to the player's inventory and triggers appropriate events.
    /// </summary>
    /// <param name="itemToAdd">The InventoryItem to add.</param>
    /// <returns>True if the item was successfully added, false otherwise.</returns>
    public bool AddItem(InventoryItem itemToAdd)
    {
        if (itemToAdd == null)
        {
            Debug.LogError("❌ Attempt to add a null item!");
            return false;
        }

        items.Add(itemToAdd);
        itemToAdd.DebugItemStats();

        Debug.Log($"📦 AddItem called: {itemToAdd.itemName}");
        Debug.Log($"   - Total items: {items.Count}");

        OnItemAdded?.Invoke(itemToAdd);
        OnInventoryChanged?.Invoke();
        OnInventoryUpdated?.Invoke();

        Debug.Log("✅ OnItemAdded and OnInventoryChanged events invoked");
        return true;
    }

    /// <summary>
    /// Removes an item from the player's inventory and triggers appropriate events.
    /// </summary>
    /// <param name="itemToRemove">The InventoryItem to remove.</param>
    /// <returns>True if the item was successfully removed, false otherwise.</returns>
    public bool RemoveItem(InventoryItem itemToRemove)
    {
        if (items.Remove(itemToRemove))
        {
            OnInventoryChanged?.Invoke();
            OnInventoryUpdated?.Invoke();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Retrieves an item from the inventory by its numeric item ID.
    /// </summary>
    /// <param name="itemId">The numeric ID of the item to find.</param>
    /// <returns>The InventoryItem if found, null otherwise.</returns>
    public InventoryItem GetItemById(int itemId)
    {
        return items.FirstOrDefault(item => item.itemID == itemId);
    }

    /// <summary>
    /// Retrieves an item from the inventory by its unique string identifier.
    /// </summary>
    /// <param name="uniqueID">The unique string identifier of the item.</param>
    /// <returns>The InventoryItem if found, null otherwise.</returns>
    public InventoryItem GetItemByUniqueID(string uniqueID)
    {
        return items.FirstOrDefault(item => item.uniqueID == uniqueID);
    }

    /// <summary>
    /// Checks if the inventory contains an item with the specified numeric ID.
    /// </summary>
    /// <param name="itemId">The numeric ID to check for.</param>
    /// <returns>True if the item exists in inventory, false otherwise.</returns>
    public bool HasItem(int itemId)
    {
        return items.Any(item => item.itemID == itemId);
    }

    /// <summary>
    /// Completely clears the inventory, including all equipped items.
    /// Also clears the EquipmentSystem to maintain consistency.
    /// </summary>
    public void ClearInventory()
    {
        Debug.Log("🧹 ClearInventory called");

        var equipmentSystem = FindAnyObjectByType<EquipmentSystem>();
        if (equipmentSystem != null)
        {
            equipmentSystem.ClearAllEquipment();
        }

        foreach (var item in items)
        {
            item.isEquipped = false;
            item.characterSlot = CharacterSlot.None;
        }

        items.Clear();

        OnInventoryChanged?.Invoke();
        OnInventoryUpdated?.Invoke();

        Debug.Log("✅ Inventory completely emptied (including equipped items)");
    }

    /// <summary>
    /// Alias for ClearInventory() for convenience and API consistency.
    /// </summary>
    public void Clear()
    {
        ClearInventory();
    }

    /// <summary>
    /// Removes the equipped status from all items in the inventory.
    /// Useful for equipment reset or character switching scenarios.
    /// </summary>
    public void RemoveAllEquippedItems()
    {
        Debug.Log("🔧 Removing all equipped items...");

        int removedCount = 0;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            if (items[i].isEquipped)
            {
                items[i].isEquipped = false;
                items[i].characterSlot = CharacterSlot.None;
                removedCount++;
            }
        }

        Debug.Log($"✅ {removedCount} equipped items removed");
    }

    /// <summary>
    /// Displays all inventory contents in the Unity console for debugging.
    /// </summary>
    [ContextMenu("Debug Inventory Contents")]
    public void DebugInventoryContents()
    {
        Debug.Log($"=== INVENTORY CONTENTS ({items.Count} items) ===");
        foreach (var item in items)
        {
            string equippedInfo = item.isEquipped ? $" [Equipped to: {item.characterSlot}]" : "";
            Debug.Log($" - {item.itemName} (ID: {item.itemID}, UID: {item.uniqueID}){equippedInfo}");
        }
    }

    /// <summary>
    /// Checks if the inventory contains an item with the specified name.
    /// </summary>
    /// <param name="itemName">The name of the item to check for.</param>
    /// <returns>True if the item exists in inventory, false otherwise.</returns>
    public bool HasItem(string itemName)
    {
        return items.Any(item => item.itemName == itemName);
    }

    /// <summary>
    /// Removes an item from the inventory by its name.
    /// </summary>
    /// <param name="itemName">The name of the item to remove.</param>
    /// <returns>True if the item was successfully removed, false otherwise.</returns>
    public bool RemoveItem(string itemName)
    {
        var item = items.FirstOrDefault(i => i.itemName == itemName);
        if (item != null)
        {
            items.Remove(item);
            OnInventoryChanged?.Invoke();
            OnInventoryUpdated?.Invoke();
            return true;
        }
        return false;
    }

    // =====================================================================================
    // ✅ SAVE/LOAD (uses existing classes from SaveData.cs)
    // =====================================================================================

    /// <summary>
    /// Creates a serializable snapshot of the current inventory state for saving.
    /// </summary>
    /// <returns>InventorySaveData containing all inventory items in serializable format.</returns>
    public InventorySaveData GetSaveData()
    {
        InventorySaveData data = new InventorySaveData();
        data.items = new List<InventoryItemSaveData>();

        Debug.Log($"💾 Salvando inventario: {items.Count} oggetti");

        foreach (var item in items)
        {
            if (item == null)
            {
                Debug.LogWarning("⚠️ Oggetto nullo nell'inventario, saltato");
                continue;
            }

            // MODIFICA QUI: Usa il metodo factory statico
            var saveData = InventoryItemSaveData.CreateFromItem(item);

            if (saveData != null)
            {
                // DEBUG: Verifica cosa stiamo salvando
                Debug.Log($"💾 Salvando oggetto: {item.itemName}");
                Debug.Log($"   - Statistiche: HP={item.hpModifier}, AGI={item.agiModifier}, STR={item.strModifier}");
                Debug.Log($"   - Rarità: {item.rarity}, Icona: {item.itemIcon?.name}");
                Debug.Log($"   - Equipaggiato: {item.isEquipped} a {item.characterSlot}");

                data.items.Add(saveData);
            }
        }

        Debug.Log($"✅ Inventario salvato con {data.items.Count} oggetti");
        return data;
    }

    /// <summary>
    /// Restores the inventory from previously saved data, attempting to reconstruct
    /// full InventoryItem objects from the WorldPrefabDatabase.
    /// </summary>
    /// <param name="data">The InventorySaveData to load from.</param>
    public void LoadFromSaveData(InventorySaveData data)
    {
        if (data == null)
        {
            Debug.LogWarning("⚠️ PlayerInventory.LoadFromSaveData: data null");
            return;
        }

        Debug.Log($"📂 Caricamento inventario: {data.items?.Count ?? 0} oggetti");

        // Fallback database load
        if (worldPrefabDatabase == null)
        {
            worldPrefabDatabase = Resources.Load<WorldPrefabDatabase>("WorldPrefabDatabase");
            Debug.Log(worldPrefabDatabase != null ?
                "✅ WorldPrefabDatabase caricato" :
                "⚠️ WorldPrefabDatabase non trovato");
        }

        items.Clear();

        foreach (var saveData in data.items)
        {
            if (saveData == null) continue;

            Debug.Log($"📦 Caricando oggetto: {saveData.itemName} (ID: {saveData.itemID})");

            // 1) PROVA A RICOSTRUIRE DAL DATABASE (per icona e stats complete)
            InventoryItem newItem = BuildInventoryItemFromDatabase(saveData.itemID, saveData.itemName);

            // 2) SE NON TROVATO, CREA NUOVO OGGETTO
            if (newItem == null)
            {
                Debug.Log($"⚠️ Oggetto non trovato nel database, creazione da dati salvati");

                // MODIFICA QUI: iconName invece di iconPath
                Sprite icon = null;
                if (!string.IsNullOrEmpty(saveData.iconName))
                {
                    // Prova diverse cartelle
                    icon = LoadItemIcon(saveData.iconName);
                }

                newItem = new InventoryItem(
                    string.IsNullOrEmpty(saveData.itemName) ? $"Item_{saveData.itemID}" : saveData.itemName,
                    saveData.itemID,
                    icon,
                    saveData.itemDescription ?? ""
                );
            }

            // 3) APPLICA TUTTI I DATI SALVATI (sovrascrive anche quelli dal database)
            ApplyAllSaveData(newItem, saveData);

            items.Add(newItem);

            // DEBUG
            newItem.DebugItemStats();
        }

        OnInventoryChanged?.Invoke();
        OnInventoryUpdated?.Invoke();

        Debug.Log($"✅ Inventario caricato: {items.Count} oggetti");
    }

    private void ApplyAllSaveData(InventoryItem item, InventoryItemSaveData saveData)
    {
        if (item == null || saveData == null) return;

        Debug.Log($"🔧 Applicando dati salvati a: {item.itemName}");

        // Identificatori
        item.uniqueID = string.IsNullOrEmpty(saveData.uniqueID) ?
            System.Guid.NewGuid().ToString() : saveData.uniqueID;

        // Stato equipaggiamento
        item.isEquipped = saveData.isEquipped;
        item.characterSlot = saveData.characterSlot;

        // Statistiche (sovrascrivi anche se dal database)
        item.hpModifier = saveData.hpModifier;
        item.agiModifier = saveData.agiModifier;
        item.strModifier = saveData.strModifier;
        item.magModifier = saveData.magModifier;
        item.accModifier = saveData.accModifier;

        // Proprietà
        item.rarity = saveData.rarity;
        item.requiredLevel = saveData.requiredLevel;
        item.isQuestItem = saveData.isQuestItem;
        item.equipSlot = saveData.equipSlot;
        item.maxStackSize = saveData.maxStackSize;
        item.currentStack = saveData.currentStack;
        item.goldValue = saveData.goldValue;
        item.isUsable = saveData.isUsable;
        item.isConsumable = saveData.isConsumable;

        // MODIFICA QUI: iconName invece di iconPath
        // Se non abbiamo icona dal database, prova a caricarla
        if (item.itemIcon == null && !string.IsNullOrEmpty(saveData.iconName))
        {
            item.itemIcon = LoadItemIcon(saveData.iconName);
        }

        Debug.Log($"✅ Dati applicati: {item.itemName} - HP: {item.hpModifier}, Rarity: {item.rarity}");
    }

    // =====================================================================================
    // ✅ REBUILD FROM DB (WorldPrefabDatabase -> BasePickable -> InventoryItem)
    // =====================================================================================

    /// <summary>
    /// Reconstructs a complete InventoryItem from the WorldPrefabDatabase using itemID.
    /// Uses reflection to access properties that may have varying naming conventions.
    /// </summary>
    /// <param name="itemID">The numeric ID of the item to reconstruct.</param>
    /// <param name="fallbackName">Fallback name if reconstruction fails.</param>
    /// <returns>Reconstructed InventoryItem, or null if reconstruction fails.</returns>
    private InventoryItem BuildInventoryItemFromDatabase(int itemID, string fallbackName)
    {
        if (worldPrefabDatabase == null)
        {
            Debug.LogWarning("⚠️ WorldPrefabDatabase NULL: cannot reconstruct stats/icon. Assign the asset in PlayerInventory.");
            return null;
        }

        BasePickable pickable = worldPrefabDatabase.GetPickableByItemID(itemID);
        if (pickable == null)
        {
            Debug.LogWarning($"⚠️ No BasePickable found for itemID={itemID}. Check WorldPrefabDatabase entries.");
            return null;
        }

        // Read "as much as possible" from pickable using reflection (so it compiles even if names change slightly)
        string name = GetString(pickable, "ItemName", "itemName", "Name", "name");
        if (string.IsNullOrEmpty(name)) name = fallbackName;
        if (string.IsNullOrEmpty(name)) name = $"Item_{itemID}";

        string desc = GetString(pickable, "Description", "description", "ItemDescription", "itemDescription");

        // MODIFICA QUI: Usa reflection per ottenere lo Sprite
        Sprite icon = GetSprite(pickable, "Icon", "icon", "ItemIcon", "itemIcon");

        // "Common" stats (if they exist)
        int s1 = GetInt(pickable, "hp", "HP", "Health", "health", "HealthBonus", "hpBonus");
        int s2 = GetInt(pickable, "attack", "Attack", "Damage", "damage", "AttackBonus", "damageBonus");
        int s3 = GetInt(pickable, "defense", "Defense", "Armor", "armor", "DefenseBonus", "armorBonus");
        int s4 = GetInt(pickable, "magic", "Magic", "Mana", "mana", "MagicBonus", "manaBonus");
        int s5 = GetInt(pickable, "speed", "Speed", "Agility", "agility", "SpeedBonus", "agilityBonus");

        object rarityObj = GetAny(pickable, "rarity", "Rarity", "itemRarity", "ItemRarity");
        ItemRarity rarity = ItemRarity.Common;
        if (rarityObj is ItemRarity r) rarity = r;

        // Try to create using "full" constructor (10 parameters as in your test)
        InventoryItem item = TryCreateInventoryItemFull(name, itemID, icon, desc, s1, s2, s3, s4, s5, rarity);

        // If that constructor doesn't exist, fallback to base constructor
        if (item == null)
        {
            item = new InventoryItem(name, itemID, icon, desc);

            // And still try to set fields via reflection if they exist
            SetAny(item, s1, "hp", "HP", "Health", "health", "HealthBonus", "hpBonus");
            SetAny(item, s2, "attack", "Attack", "Damage", "damage", "AttackBonus", "damageBonus");
            SetAny(item, s3, "defense", "Defense", "Armor", "armor", "DefenseBonus", "armorBonus");
            SetAny(item, s4, "magic", "Magic", "Mana", "mana", "MagicBonus", "manaBonus");
            SetAny(item, s5, "speed", "Speed", "Agility", "agility", "SpeedBonus", "agilityBonus");
            SetAny(item, rarity, "rarity", "Rarity", "itemRarity", "ItemRarity");
        }

        return item;
    }

    /// <summary>
    /// Attempts to create an InventoryItem using a specific 10-parameter constructor via reflection.
    /// </summary>
    /// <param name="name">Item name.</param>
    /// <param name="id">Item ID.</param>
    /// <param name="icon">Item icon sprite.</param>
    /// <param name="desc">Item description.</param>
    /// <param name="s1">Stat 1 value.</param>
    /// <param name="s2">Stat 2 value.</param>
    /// <param name="s3">Stat 3 value.</param>
    /// <param name="s4">Stat 4 value.</param>
    /// <param name="s5">Stat 5 value.</param>
    /// <param name="rarity">Item rarity.</param>
    /// <returns>New InventoryItem instance if constructor exists, null otherwise.</returns>
    private InventoryItem TryCreateInventoryItemFull(
        string name, int id, Sprite icon, string desc,
        int s1, int s2, int s3, int s4, int s5, ItemRarity rarity)
    {
        try
        {
            // Look for constructor: (string,int,Sprite,string,int,int,int,int,int,ItemRarity)
            var ctors = typeof(InventoryItem).GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            foreach (var c in ctors)
            {
                var p = c.GetParameters();
                if (p.Length != 10) continue;

                if (p[0].ParameterType == typeof(string) &&
                    p[1].ParameterType == typeof(int) &&
                    p[2].ParameterType == typeof(Sprite) &&
                    p[3].ParameterType == typeof(string) &&
                    p[4].ParameterType == typeof(int) &&
                    p[5].ParameterType == typeof(int) &&
                    p[6].ParameterType == typeof(int) &&
                    p[7].ParameterType == typeof(int) &&
                    p[8].ParameterType == typeof(int) &&
                    p[9].ParameterType == typeof(ItemRarity))
                {
                    return (InventoryItem)c.Invoke(new object[] { name, id, icon, desc, s1, s2, s3, s4, s5, rarity });
                }
            }
        }
        catch
        {
            // Ignore
        }

        return null;
    }

    // =====================================================================================
    // Reflection helpers (robust)
    // =====================================================================================

    /// <summary>
    /// Gets any field or property value from an object using reflection with multiple possible names.
    /// </summary>
    private static object GetAny(object obj, params string[] names)
    {
        if (obj == null) return null;
        var t = obj.GetType();

        foreach (var n in names)
        {
            var p = t.GetProperty(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null) return p.GetValue(obj);

            var f = t.GetField(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null) return f.GetValue(obj);
        }

        return null;
    }

    /// <summary>
    /// Gets a string field or property value from an object using reflection.
    /// </summary>
    private static string GetString(object obj, params string[] names)
    {
        var v = GetAny(obj, names);
        return v as string;
    }

    /// <summary>
    /// Gets a Sprite field or property value from an object using reflection.
    /// </summary>
    private static Sprite GetSprite(object obj, params string[] names)
    {
        var v = GetAny(obj, names);
        return v as Sprite;
    }

    /// <summary>
    /// Gets an integer field or property value from an object using reflection.
    /// </summary>
    private static int GetInt(object obj, params string[] names)
    {
        var v = GetAny(obj, names);
        if (v == null) return 0;

        if (v is int i) return i;
        if (v is float f) return Mathf.RoundToInt(f);

        int parsed;
        if (int.TryParse(v.ToString(), out parsed)) return parsed;

        return 0;
    }

    /// <summary>
    /// Sets any field or property value on an object using reflection with multiple possible names.
    /// </summary>
    private static bool SetAny(object target, object value, params string[] names)
    {
        if (target == null) return false;
        var t = target.GetType();

        foreach (var n in names)
        {
            var p = t.GetProperty(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null && p.CanWrite)
            {
                try
                {
                    if (value != null && !p.PropertyType.IsAssignableFrom(value.GetType()))
                    {
                        // Try basic conversion
                        object converted = Convert.ChangeType(value, p.PropertyType);
                        p.SetValue(target, converted);
                    }
                    else
                    {
                        p.SetValue(target, value);
                    }
                    return true;
                }
                catch { }
            }

            var f = t.GetField(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null)
            {
                try
                {
                    if (value != null && !f.FieldType.IsAssignableFrom(value.GetType()))
                    {
                        object converted = Convert.ChangeType(value, f.FieldType);
                        f.SetValue(target, converted);
                    }
                    else
                    {
                        f.SetValue(target, value);
                    }
                    return true;
                }
                catch { }
            }
        }

        return false;
    }

    /// <summary>
    /// Removes a single item instance from the inventory by uniqueID.
    /// This is the safest removal method when multiple identical items exist (same itemID).
    /// Triggers inventory events for UI refresh and state synchronization.
    /// </summary>
    /// <param name="uniqueID">Unique instance identifier to remove.</param>
    /// <returns>True if removed, false otherwise.</returns>
    public bool RemoveItemByUniqueID(string uniqueID)
    {
        if (string.IsNullOrEmpty(uniqueID))
        {
            Debug.LogWarning("⚠️ RemoveItemByUniqueID: uniqueID is null/empty");
            return false;
        }

        var item = items.FirstOrDefault(i => i != null && i.uniqueID == uniqueID);
        if (item != null)
        {
            items.Remove(item);

            OnInventoryChanged?.Invoke();
            OnInventoryUpdated?.Invoke();

            Debug.Log($"🗑️ RemoveItemByUniqueID: removed UID={uniqueID} (remaining total items: {items.Count})");
            return true;
        }

        Debug.LogWarning($"⚠️ RemoveItemByUniqueID: UID={uniqueID} not found");
        return false;
    }

    /// <summary>
    /// Removes a single item instance from the inventory by itemID (first match).
    /// Triggers inventory events for UI refresh and state synchronization.
    /// </summary>
    /// <param name="itemID">The numeric ID of the item to remove.</param>
    /// <returns>True if removed, false otherwise.</returns>
    public bool RemoveOneByID(int itemID)
    {
        var item = items.FirstOrDefault(i => i != null && i.itemID == itemID);
        if (item != null)
        {
            items.Remove(item);
            OnInventoryChanged?.Invoke();
            OnInventoryUpdated?.Invoke();
            Debug.Log($"🗑️ RemoveOneByID: removed itemID={itemID} (remaining total items: {items.Count})");
            return true;
        }
        Debug.LogWarning($"⚠️ RemoveOneByID: itemID={itemID} not found");
        return false;
    }

    private Sprite LoadItemIcon(string iconName)
    {
        if (string.IsNullOrEmpty(iconName))
        {
            Debug.LogWarning("⚠️ Nome icona vuoto");
            return null;
        }

        // Rimuovi estensione .png se presente
        if (iconName.EndsWith(".png") || iconName.EndsWith(".jpg"))
        {
            iconName = System.IO.Path.GetFileNameWithoutExtension(iconName);
        }

        // Cerca in diverse cartelle comuni
        string[] possiblePaths = {
        $"Items/Icons/{iconName}",
        $"Icons/Items/{iconName}",
        $"UI/Icons/{iconName}",
        $"Sprites/Items/{iconName}",
        iconName // Percorso completo
    };

        foreach (var path in possiblePaths)
        {
            Sprite sprite = Resources.Load<Sprite>(path);
            if (sprite != null)
            {
                Debug.Log($"✅ Icona caricata: {path}");
                return sprite;
            }
        }

        Debug.LogWarning($"⚠️ Icona non trovata: {iconName} (tentati paths: {string.Join(", ", possiblePaths)})");
        return null;
    }
}