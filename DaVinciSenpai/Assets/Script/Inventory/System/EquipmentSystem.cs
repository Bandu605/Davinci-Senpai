// -----------------------------------------------------------------------------------------
// File: Script/Inventory/System/EquipmentSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Centralized system for managing character equipment across all party members.
/// Handles equipping, unequipping, stat calculation, persistence, and UI synchronization.
/// Implements singleton pattern with PlayerPrefs-based save/load functionality.
/// </summary>
public class EquipmentSystem : MonoBehaviour
{
    /// <summary>
    /// Gets the singleton instance of the EquipmentSystem.
    /// </summary>
    public static EquipmentSystem Instance { get; private set; }

    [Header("Equipment Slots")]
    /// <summary>
    /// Nested dictionary structure: CharacterSlot -> EquipmentSlot -> InventoryItem
    /// Organizes equipped items by character and equipment slot.
    /// </summary>
    public Dictionary<CharacterSlot, Dictionary<EquipmentSlot, InventoryItem>> equippedItems;

    [Header("References")]
    [SerializeField] private PlayerInventory playerInventory;

    /// <summary>
    /// Event triggered when an item is successfully equipped.
    /// Parameters: CharacterSlot, EquipmentSlot, equipped InventoryItem
    /// </summary>
    public System.Action<CharacterSlot, EquipmentSlot, InventoryItem> OnItemEquipped;

    /// <summary>
    /// Event triggered when an item is successfully unequipped.
    /// Parameters: CharacterSlot, EquipmentSlot, unequipped InventoryItem
    /// </summary>
    public System.Action<CharacterSlot, EquipmentSlot, InventoryItem> OnItemUnequipped;

    /// <summary>
    /// Initializes the singleton instance and sets up equipment data structures.
    /// Implements persistent singleton pattern across scene loads.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeEquipmentSlots();
            LoadEquipmentData();
            Debug.Log("✅ EquipmentSystem initialized as singleton with DontDestroyOnLoad");
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    /// <summary>
    /// Ensures PlayerInventory reference is available after all objects are initialized.
    /// </summary>
    private void Start()
    {
        if (playerInventory == null)
            playerInventory = FindAnyObjectByType<PlayerInventory>();
    }

    /// <summary>
    /// Initializes the equipment slot structure for all character slots.
    /// Creates empty dictionaries for each character slot with default null values.
    /// </summary>
    public void InitializeEquipmentSlots()
    {
        equippedItems = new Dictionary<CharacterSlot, Dictionary<EquipmentSlot, InventoryItem>>();
        foreach (CharacterSlot slot in System.Enum.GetValues(typeof(CharacterSlot)))
        {
            if (slot == CharacterSlot.None) continue;
            equippedItems[slot] = new Dictionary<EquipmentSlot, InventoryItem>
            {
                { EquipmentSlot.Weapon, null },
                { EquipmentSlot.Armor, null },
                { EquipmentSlot.Shield, null }
            };
        }
        Debug.Log($"✅ Equipment slots initialized for {equippedItems.Count} characters");
    }

    /// <summary>
    /// Equips an item to a specific character slot, handling validation and stat updates.
    /// </summary>
    /// <param name="item">The InventoryItem to equip.</param>
    /// <param name="characterSlot">The CharacterSlot to equip the item to.</param>
    /// <returns>True if equipping was successful, false otherwise.</returns>
    public bool EquipItem(InventoryItem item, CharacterSlot characterSlot)
    {
        if (item == null || !item.IsEquippable())
        {
            Debug.LogWarning($"❌ Cannot equip item: {item?.itemName} - Not equippable");
            return false;
        }

        if (!CanEquipItem(item, characterSlot))
        {
            Debug.LogWarning($"❌ Cannot equip {item.itemName} to {characterSlot}");
            return false;
        }

        EquipmentSlot targetSlot = item.equipSlot;

        // Unequip any existing item in the slot
        UnequipItem(characterSlot, targetSlot);

        // Equip the new item
        equippedItems[characterSlot][targetSlot] = item;
        item.isEquipped = true;
        item.characterSlot = characterSlot;

        // Update stats and trigger events
        UpdateCharacterStats(characterSlot);
        OnItemEquipped?.Invoke(characterSlot, targetSlot, item);
        SaveEquipmentState();

        Debug.Log($"✅ Equipped {item.itemName} to {characterSlot} in {targetSlot} slot");
        return true;
    }

    /// <summary>
    /// Silently equips an item without triggering events or validation.
    /// Used for save/load operations and initialization.
    /// </summary>
    /// <param name="item">The InventoryItem to equip.</param>
    /// <param name="characterSlot">The CharacterSlot to equip to.</param>
    /// <param name="slot">The specific EquipmentSlot to use.</param>
    /// <returns>True if silent equipping was successful, false otherwise.</returns>
    public bool EquipItemSilently(InventoryItem item, CharacterSlot characterSlot, EquipmentSlot slot)
    {
        if (!equippedItems.ContainsKey(characterSlot) || !equippedItems[characterSlot].ContainsKey(slot))
        {
            Debug.LogError($"❌ EquipmentSystem.EquipItemSilently: Invalid slot {characterSlot}.{slot}");
            return false;
        }

        if (item == null)
        {
            Debug.LogError($"❌ EquipmentSystem.EquipItemSilently: Item is null for {characterSlot}.{slot}");
            return false;
        }

        // Prima rimuovi eventuali equipaggiamenti esistenti
        var currentItem = equippedItems[characterSlot][slot];
        if (currentItem != null)
        {
            currentItem.isEquipped = false;
            currentItem.characterSlot = CharacterSlot.None;
        }

        // Equipaggia il nuovo oggetto
        equippedItems[characterSlot][slot] = item;
        item.isEquipped = true;
        item.characterSlot = characterSlot;

        Debug.Log($"🔇 EquipmentSystem.EquipItemSilently: {item.itemName} to {characterSlot} in {slot} slot");
        return true;
    }

    /// <summary>
    /// Unequips an item from a specific character slot and equipment slot.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to unequip from.</param>
    /// <param name="slot">The EquipmentSlot to clear.</param>
    /// <returns>True if unequipping was successful, false otherwise.</returns>
    public bool UnequipItem(CharacterSlot characterSlot, EquipmentSlot slot)
    {
        if (!equippedItems.ContainsKey(characterSlot)) return false;

        var currentItem = equippedItems[characterSlot][slot];
        if (currentItem != null)
        {
            Debug.Log($"🔧 UnequipItem: Removing {currentItem.itemName} from {characterSlot}");
            currentItem.isEquipped = false;
            currentItem.characterSlot = CharacterSlot.None;
            equippedItems[characterSlot][slot] = null;

            // Update stats and trigger events
            UpdateCharacterStats(characterSlot);
            OnItemUnequipped?.Invoke(characterSlot, slot, currentItem);
            SaveEquipmentState();

            Debug.Log($"✅ Unequipped {currentItem.itemName} from {characterSlot}");
            return true;
        }
        return false;
    }

    /// <summary>
    /// Validates if an item can be equipped to a specific character slot.
    /// </summary>
    /// <param name="item">The InventoryItem to validate.</param>
    /// <param name="characterSlot">The target CharacterSlot.</param>
    /// <returns>True if the item can be equipped, false otherwise.</returns>
    public bool CanEquipItem(InventoryItem item, CharacterSlot characterSlot)
    {
        if (item == null) return false;

        if (item.requiredLevel > GetCharacterLevel(characterSlot))
        {
            Debug.LogWarning($"❌ Character level too low for {item.itemName}");
            return false;
        }

        if (item.equipSlot == EquipmentSlot.None)
        {
            Debug.LogWarning($"❌ Item {item.itemName} has no equipment slot");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Retrieves the currently equipped item in a specific character and equipment slot.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to check.</param>
    /// <param name="slot">The EquipmentSlot to check.</param>
    /// <returns>The equipped InventoryItem, or null if slot is empty.</returns>
    public InventoryItem GetEquippedItem(CharacterSlot characterSlot, EquipmentSlot slot)
    {
        if (equippedItems.ContainsKey(characterSlot) && equippedItems[characterSlot].ContainsKey(slot))
        {
            return equippedItems[characterSlot][slot];
        }
        return null;
    }

    /// <summary>
    /// Calculates total character statistics including base stats and equipment bonuses.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to calculate stats for.</param>
    /// <returns>CharacterStats with combined base and equipment values.</returns>
    public CharacterStats GetCharacterStats(CharacterSlot characterSlot)
    {
        CharacterStats totalStats = new CharacterStats();

        // Get base stats from PartyManager
        var characterData = PartyManager.Instance.GetCharacterData(characterSlot);
        if (characterData != null)
        {
            totalStats = characterData.baseStats;
        }

        // Add equipment bonuses
        if (equippedItems.ContainsKey(characterSlot))
        {
            foreach (var equippedItem in equippedItems[characterSlot].Values)
            {
                if (equippedItem != null)
                {
                    totalStats.hp += equippedItem.hpModifier;
                    totalStats.agility += equippedItem.agiModifier;
                    totalStats.strength += equippedItem.strModifier;
                    totalStats.magic += equippedItem.magModifier;
                    totalStats.accuracy += equippedItem.accModifier;
                }
            }
        }

        return totalStats;
    }

    /// <summary>
    /// Updates character statistics for a specific character slot and notifies the PartyManager.
    /// Changed from private to public for external access.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to update.</param>
    public void UpdateCharacterStats(CharacterSlot characterSlot)
    {
        CharacterStats newEquipmentStats = CalculateEquipmentStats(characterSlot);
        newEquipmentStats.DebugStats($"EquipmentSystem - New EQUIP stats for {characterSlot}: ");

        if (PartyManager.Instance != null)
        {
            PartyManager.Instance.UpdateCharacterStats(characterSlot, newEquipmentStats);
            var finalStats = PartyManager.Instance.GetCharacterTotalStats(characterSlot);
            finalStats.DebugStats($"✅ FINAL statistics for {characterSlot} after update: ");
        }
        else
        {
            Debug.LogError("❌ PartyManager.Instance is null!");
        }
    }

    /// <summary>
    /// Calculates the total stat bonuses from equipped items for a specific character.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to calculate for.</param>
    /// <returns>CharacterStats containing only equipment bonuses.</returns>
    private CharacterStats CalculateEquipmentStats(CharacterSlot characterSlot)
    {
        CharacterStats equipmentStats = new CharacterStats();

        if (equippedItems.ContainsKey(characterSlot))
        {
            foreach (var equippedItem in equippedItems[characterSlot].Values)
            {
                if (equippedItem != null)
                {
                    equipmentStats.hp += equippedItem.hpModifier;
                    equipmentStats.agility += equippedItem.agiModifier;
                    equipmentStats.strength += equippedItem.strModifier;
                    equipmentStats.magic += equippedItem.magModifier;
                    equipmentStats.accuracy += equippedItem.accModifier;

                    Debug.Log($"📦 {equippedItem.itemName} adds: HP+{equippedItem.hpModifier}, AGI+{equippedItem.agiModifier}, STR+{equippedItem.strModifier}, MAG+{equippedItem.magModifier}, ACC+{equippedItem.accModifier}");
                }
            }
        }

        return equipmentStats;
    }

    /// <summary>
    /// Retrieves the level of a character in a specific slot.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to check.</param>
    /// <returns>The character's level, or 1 if not found.</returns>
    private int GetCharacterLevel(CharacterSlot characterSlot)
    {
        var characterData = PartyManager.Instance.GetCharacterData(characterSlot);
        return characterData?.level ?? 1;
    }

    /// <summary>
    /// Saves the current equipment state to PlayerPrefs for persistence.
    /// Stores unique item identifiers for each character/equipment slot combination.
    /// </summary>
    public void SaveEquipmentState()
    {
        Debug.Log("💾 Saving equipment state to PlayerPrefs...");

        foreach (var characterEntry in equippedItems)
        {
            foreach (var slotEntry in characterEntry.Value)
            {
                string key = $"EQUIP_{characterEntry.Key}_{slotEntry.Key}";
                if (slotEntry.Value != null && !string.IsNullOrEmpty(slotEntry.Value.uniqueID))
                {
                    PlayerPrefs.SetString(key, slotEntry.Value.uniqueID);
                    Debug.Log($"💾 Saved: {key} = {slotEntry.Value.uniqueID}");
                }
                else
                {
                    PlayerPrefs.DeleteKey(key);
                }
            }
        }

        PlayerPrefs.Save();
        Debug.Log("✅ Equipment state saved to PlayerPrefs");
    }

    /// <summary>
    /// Loads equipment data from PlayerPrefs and reconstructs the equipped items.
    /// Matches saved unique IDs with items in the player's inventory.
    /// </summary>
    public void LoadEquipmentData()
    {
        Debug.Log("🔄 Loading equipment data from PlayerPrefs...");

        if (playerInventory == null)
        {
            playerInventory = FindAnyObjectByType<PlayerInventory>();
            if (playerInventory == null) return;
        }

        foreach (CharacterSlot character in System.Enum.GetValues(typeof(CharacterSlot)))
        {
            if (character == CharacterSlot.None) continue;

            foreach (EquipmentSlot slot in new[] { EquipmentSlot.Weapon, EquipmentSlot.Armor, EquipmentSlot.Shield })
            {
                string key = $"EQUIP_{character}_{slot}";
                if (PlayerPrefs.HasKey(key))
                {
                    string itemUniqueID = PlayerPrefs.GetString(key);
                    InventoryItem item = playerInventory.items
                        .Find(i => i.uniqueID == itemUniqueID);

                    if (item != null)
                    {
                        equippedItems[character][slot] = item;
                        item.isEquipped = true;
                        item.characterSlot = character;
                        Debug.Log($"📂 Loaded: {item.itemName} to {character} {slot}");
                    }
                    else
                    {
                        Debug.LogWarning($"⚠️ Item with UniqueID {itemUniqueID} not found in inventory");
                        PlayerPrefs.DeleteKey(key);
                    }
                }
            }
        }

        // Update character stats after loading
        foreach (CharacterSlot character in equippedItems.Keys)
        {
            UpdateCharacterStats(character);
        }

        Debug.Log("✅ Equipment data loaded from PlayerPrefs");
    }

    /// <summary>
    /// Completely clears all equipment from all characters.
    /// Resets item states and saves the empty state.
    /// </summary>
    public void ClearAllEquipment()
    {
        Debug.Log("🧹 Complete cleanup of all equipment...");

        if (equippedItems != null)
        {
            foreach (var characterEntry in equippedItems)
            {
                foreach (var slotEntry in characterEntry.Value)
                {
                    if (slotEntry.Value != null)
                    {
                        slotEntry.Value.isEquipped = false;
                        slotEntry.Value.characterSlot = CharacterSlot.None;
                        equippedItems[characterEntry.Key][slotEntry.Key] = null;
                    }
                }
            }
        }

        SaveEquipmentState();
        Debug.Log("✅ All equipment removed");
    }

    /// <summary>
    /// Displays debug information about equipment for a specific character slot.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to debug.</param>
    public void DebugEquipment(CharacterSlot characterSlot)
    {
        if (!equippedItems.ContainsKey(characterSlot)) return;

        Debug.Log($"=== {characterSlot} EQUIPMENT ===");
        foreach (var slot in equippedItems[characterSlot])
        {
            string itemName = slot.Value != null ? slot.Value.itemName : "Empty";
            string equippedStatus = slot.Value != null ? $" (Equipped: {slot.Value.isEquipped}, To: {slot.Value.characterSlot})" : "";
            Debug.Log($"  {slot.Key}: {itemName}{equippedStatus}");
        }

        GetCharacterStats(characterSlot).DebugStats("Total Stats: ");
    }

    /// <summary>
    /// Manually triggers equipment save (ContextMenu method for editor testing).
    /// </summary>
    [ContextMenu("Save Equipment Now")]
    public void SaveEquipmentNow()
    {
        SaveEquipmentState();
        Debug.Log("💾 Equipment saved manually");
    }

    /// <summary>
    /// Clears all equipment data from PlayerPrefs and memory (ContextMenu method).
    /// </summary>
    [ContextMenu("Clear All Equipment Data")]
    public void ClearAllEquipmentData()
    {
        foreach (CharacterSlot character in System.Enum.GetValues(typeof(CharacterSlot)))
        {
            if (character == CharacterSlot.None) continue;

            foreach (EquipmentSlot slot in new[] { EquipmentSlot.Weapon, EquipmentSlot.Armor, EquipmentSlot.Shield })
            {
                string key = $"EQUIP_{character}_{slot}";
                PlayerPrefs.DeleteKey(key);

                if (equippedItems.ContainsKey(character) && equippedItems[character].ContainsKey(slot))
                {
                    var item = equippedItems[character][slot];
                    if (item != null)
                    {
                        item.isEquipped = false;
                        item.characterSlot = CharacterSlot.None;
                    }
                    equippedItems[character][slot] = null;
                }
            }
        }

        PlayerPrefs.Save();
        Debug.Log("🧹 All equipment data cleared");
    }

    /// <summary>
    /// Displays comprehensive debug information about all equipment (ContextMenu method).
    /// </summary>
    [ContextMenu("Debug All Equipment")]
    public void DebugAllEquipment()
    {
        Debug.Log("=== ALL EQUIPMENT DEBUG ===");

        if (equippedItems == null)
        {
            Debug.LogError("❌ equippedItems is null!");
            return;
        }

        foreach (var characterEntry in equippedItems)
        {
            Debug.Log($"👤 {characterEntry.Key}:");
            foreach (var slotEntry in characterEntry.Value)
            {
                string itemName = slotEntry.Value != null ? slotEntry.Value.itemName : "Empty";
                string uid = slotEntry.Value != null ? $" (UID: {slotEntry.Value.uniqueID})" : "";
                Debug.Log($"  {slotEntry.Key}: {itemName}{uid}");
            }
        }
    }

    /// <summary>
    /// Saves equipment state automatically when the application quits.
    /// </summary>
    private void OnApplicationQuit()
    {
        SaveEquipmentState();
    }

    /// <summary>
    /// Ottiene tutti gli oggetti equipaggiati per un personaggio specifico.
    /// </summary>
    /// <param name="characterSlot">Il CharacterSlot da verificare.</param>
    /// <returns>Dizionario con slot equipaggiamento -> oggetto equipaggiato.</returns>
    public Dictionary<EquipmentSlot, InventoryItem> GetCharacterEquipment(CharacterSlot characterSlot)
    {
        if (equippedItems.ContainsKey(characterSlot))
        {
            return new Dictionary<EquipmentSlot, InventoryItem>(equippedItems[characterSlot]);
        }
        return new Dictionary<EquipmentSlot, InventoryItem>();
    }

    /// <summary>
    /// Controlla se un personaggio ha un oggetto equipaggiato in uno slot specifico.
    /// </summary>
    /// <param name="characterSlot">Il CharacterSlot da verificare.</param>
    /// <param name="equipmentSlot">Lo EquipmentSlot da verificare.</param>
    /// <returns>True se lo slot è occupato, False altrimenti.</returns>
    public bool HasEquipmentInSlot(CharacterSlot characterSlot, EquipmentSlot equipmentSlot)
    {
        return equippedItems.ContainsKey(characterSlot) &&
               equippedItems[characterSlot].ContainsKey(equipmentSlot) &&
               equippedItems[characterSlot][equipmentSlot] != null;
    }
}