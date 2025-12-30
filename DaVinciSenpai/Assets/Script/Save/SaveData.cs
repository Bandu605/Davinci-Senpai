// -----------------------------------------------------------------------------------------
// File: Script/Save/SaveData.cs
// Version: betha 1.2.1 (FIXED: Sprite serialization)
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;

/// <summary>
/// Main container for all game save data. This serializable class contains
/// all necessary information to save and restore a complete game state.
/// </summary>
[Serializable]
public class SaveData
{
    /// <summary>
    /// Name of the scene the player is currently in when the game was saved.
    /// Used to restore the correct scene on load.
    /// </summary>
    public string currentSceneName;

    /// <summary>
    /// Player-specific data including position and rotation.
    /// </summary>
    public PlayerSaveData player = new PlayerSaveData();

    /// <summary>
    /// List of all quests and their current states.
    /// </summary>
    public List<QuestSaveEntry> quests = new List<QuestSaveEntry>();

    /// <summary>
    /// Player's inventory contents including items, quantities, and equipment status.
    /// </summary>
    public InventorySaveData playerInventory = new InventorySaveData();

    /// <summary>
    /// Current equipment state across all characters and slots.
    /// </summary>
    public EquipmentStateSaveData equipmentState = new EquipmentStateSaveData();

    /// <summary>
    /// Data for dynamically spawned objects in the world that need to persist.
    /// </summary>
    public List<SpawnedObjectData> spawnedObjects = new List<SpawnedObjectData>();

    // NUOVO: Salva lo stato del party
    public PartySaveData partyState = new PartySaveData();
}

// ============================================================
// PARTY SAVE DATA
// ============================================================

/// <summary>
/// NUOVA CLASSE: Salva lo stato completo del party.
/// </summary>
[Serializable]
public class PartySaveData
{
    /// <summary>
    /// Lista dei membri attivi nel party (CharacterSlot).
    /// </summary>
    public List<CharacterSlot> activePartyMembers = new List<CharacterSlot>();

    /// <summary>
    /// Personaggio attualmente controllato dal giocatore.
    /// </summary>
    public CharacterSlot currentActiveCharacter = CharacterSlot.Shito;

    /// <summary>
    /// Stato di sblocco, livello ed XP di tutti i personaggi.
    /// </summary>
    public List<CharacterUnlockData> characterUnlocks = new List<CharacterUnlockData>();
}

/// <summary>
/// NUOVA CLASSE: Salva lo stato di sblocco di un singolo personaggio.
/// </summary>
[Serializable]
public class CharacterUnlockData
{
    public CharacterSlot characterSlot;
    public bool isUnlocked;
    public int level = 1;
    public int currentXp = 0;
}

// ============================================================
// PLAYER DATA
// ============================================================

/// <summary>
/// Contains player-specific data including transform information.
/// </summary>
[Serializable]
public class PlayerSaveData
{
    /// <summary>
    /// Player's X position in world space.
    /// </summary>
    public float posX;

    /// <summary>
    /// Player's Y position in world space.
    /// </summary>
    public float posY;

    /// <summary>
    /// Player's Z position in world space.
    /// </summary>
    public float posZ;

    /// <summary>
    /// Player's Y-axis rotation (yaw).
    /// </summary>
    public float rotY;
}

// ============================================================
// QUEST DATA
// ============================================================

/// <summary>
/// Save entry for a single quest. Contains all necessary data
/// to restore a quest's complete state including objectives.
/// </summary>
[Serializable]
public class QuestSaveEntry
{
    /// <summary>
    /// Unique identifier for the quest.
    /// </summary>
    public string questID;

    /// <summary>
    /// Current status of the quest. Converted from QuestStatus enum to int for serialization.
    /// </summary>
    public int status; // Convertito da QuestStatus enum a int

    /// <summary>
    /// List of all objectives associated with this quest and their current states.
    /// </summary>
    public List<ObjectiveSaveEntry> objectives = new List<ObjectiveSaveEntry>();
}

/// <summary>
/// Save entry for a single quest objective. Tracks progress
/// and activation state of individual objectives.
/// </summary>
[Serializable]
public class ObjectiveSaveEntry
{
    /// <summary>
    /// Unique identifier for the objective within its parent quest.
    /// </summary>
    public string objectiveID;

    /// <summary>
    /// Current progress value for the objective (e.g., items collected, enemies defeated).
    /// </summary>
    public int currentProgress;

    /// <summary>
    /// Whether this objective is currently active and being tracked.
    /// </summary>
    public bool isActive;
}

// ============================================================
// INVENTORY DATA
// ============================================================

/// <summary>
/// Container for inventory save data. Contains all items currently in the player's inventory.
/// </summary>
[Serializable]
public class InventorySaveData
{
    /// <summary>
    /// List of all inventory items with their current states.
    /// </summary>
    public List<InventoryItemSaveData> items = new List<InventoryItemSaveData>();
}

/// <summary>
/// Save data for a single inventory item. Contains all properties needed
/// to restore the item's exact state.
/// </summary>
[Serializable]
public class InventoryItemSaveData
{
    public int itemID;
    public string itemName;
    public int quantity = 1;
    public string uniqueID;
    public bool isEquipped;
    public string equippedToCharacter;

    // AGGIUNGI QUESTI CAMPI (coerenti con InventoryItem)
    public int hpModifier = 0;
    public int agiModifier = 0;
    public int strModifier = 0;
    public int magModifier = 0;
    public int accModifier = 0;
    public ItemRarity rarity = ItemRarity.Common;
    public string itemDescription = "";
    public string iconName = ""; // SOLO NOME, non Sprite
    public int requiredLevel = 1;
    public bool isQuestItem = false;
    public EquipmentSlot equipSlot = EquipmentSlot.None;
    public CharacterSlot characterSlot = CharacterSlot.None;
    public int maxStackSize = 1;
    public int currentStack = 1;
    public int goldValue = 0;
    public bool isUsable = false;
    public bool isConsumable = false;

    // Costruttore vuoto per serializzazione
    public InventoryItemSaveData() { }

    // Metodo factory statico che non usa Sprite direttamente
    public static InventoryItemSaveData CreateFromItem(InventoryItem item)
    {
        if (item == null) return null;

        return new InventoryItemSaveData
        {
            itemID = item.itemID,
            itemName = item.itemName,
            uniqueID = item.uniqueID,
            isEquipped = item.isEquipped,
            equippedToCharacter = item.characterSlot.ToString(),

            // Copia tutte le proprietà
            hpModifier = item.hpModifier,
            agiModifier = item.agiModifier,
            strModifier = item.strModifier,
            magModifier = item.magModifier,
            accModifier = item.accModifier,
            rarity = item.rarity,
            itemDescription = item.itemDescription ?? "",
            iconName = item.itemIcon != null ? item.itemIcon.name : "",
            requiredLevel = item.requiredLevel,
            isQuestItem = item.isQuestItem,
            equipSlot = item.equipSlot,
            characterSlot = item.characterSlot,
            maxStackSize = item.maxStackSize,
            currentStack = item.currentStack,
            goldValue = item.goldValue,
            isUsable = item.isUsable,
            isConsumable = item.isConsumable
        };
    }
}

// ============================================================
// EQUIPMENT DATA
// ============================================================

/// <summary>
/// Container for equipment state data across all characters.
/// </summary>
[Serializable]
public class EquipmentStateSaveData
{
    /// <summary>
    /// List of all equipment slots and what items are currently equipped in them.
    /// </summary>
    public List<EquipmentSlotSaveData> equippedItems = new List<EquipmentSlotSaveData>();
}

/// <summary>
/// Save data for a single equipment slot. Maps items to specific character slots.
/// </summary>
[Serializable]
public class EquipmentSlotSaveData
{
    /// <summary>
    /// Character identifier that owns this equipment slot.
    /// </summary>
    public CharacterSlot characterSlot;

    /// <summary>
    /// Type of equipment slot (e.g., "Weapon", "Armor", "Accessory").
    /// </summary>
    public EquipmentSlot equipmentSlot;

    /// <summary>
    /// Unique ID of the item currently equipped in this slot.
    /// References an item in the inventory save data.
    /// </summary>
    public string itemUniqueID;
}

// ============================================================
// WORLD DATA
// ============================================================

/// <summary>
/// Save data for dynamically spawned objects in the game world.
/// Used to persist objects that are created during gameplay.
/// </summary>
[Serializable]
public class SpawnedObjectData
{
    /// <summary>
    /// Unique identifier for this spawned object instance.
    /// </summary>
    public string uniqueID;

    /// <summary>
    /// Identifier of the prefab used to spawn this object.
    /// </summary>
    public string prefabID;

    /// <summary>
    /// World X position of the object.
    /// </summary>
    public float posX;

    /// <summary>
    /// World Y position of the object.
    /// </summary>
    public float posY;

    /// <summary>
    /// World Z position of the object.
    /// </summary>
    public float posZ;

    /// <summary>
    /// Y-axis rotation of the object.
    /// </summary>
    public float rotY;

    /// <summary>
    /// Whether the object is currently active in the scene.
    /// </summary>
    public bool isActive;
}