// -----------------------------------------------------------------------------------------
// File: Script/Save/GameSaveManager.cs
// Version: beta 1.2.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine.SceneManagement;

/// <summary>
/// Gestore centrale del sistema di salvataggio e caricamento del gioco.
/// Implementa il pattern Singleton e gestisce la serializzazione/deserializzazione
/// di tutti gli stati di gioco rilevanti (player, mondo, inventario, missioni, party).
/// </summary>
public class GameSaveManager : MonoBehaviour
{
    // Singleton pattern per accesso globale
    public static GameSaveManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private WorldPrefabDatabase worldPrefabDatabase; // Database dei prefab del mondo

    /// <summary>
    /// Inizializza il Singleton e rende persistente l'oggetto tra le scene.
    /// </summary>
    private void Awake()
    {
        // Implementazione del pattern Singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        Debug.Log("[GameSaveManager] Initialized");
    }

    /// <summary>
    /// Costruisce il percorso completo del file di salvataggio.
    /// </summary>
    /// <param name="slotId">Identificatore dello slot di salvataggio</param>
    /// <returns>Percorso assoluto del file di salvataggio</returns>
    private string GetSaveFilePath(string slotId)
    {
        string fileName = string.IsNullOrEmpty(slotId) ? "save.json" : $"{slotId}.json";
        return Path.Combine(Application.persistentDataPath, fileName);
    }

    /// <summary>
    /// Verifica l'esistenza di un salvataggio per lo slot specificato.
    /// </summary>
    /// <param name="slotId">Identificatore dello slot da verificare</param>
    /// <returns>True se esiste un salvataggio, altrimenti False</returns>
    public bool HasSave(string slotId)
    {
        string path = GetSaveFilePath(slotId);
        bool exists = File.Exists(path);
        Debug.Log($"[GameSaveManager] HasSave('{slotId}') = {exists} (path: {path})");
        return exists;
    }

    /// <summary>
    /// Avvia la procedura di salvataggio asincrona.
    /// </summary>
    /// <param name="slotId">Identificatore dello slot di salvataggio</param>
    public void SaveGame(string slotId)
    {
        StartCoroutine(SaveGameRoutine(slotId));
    }

    /// <summary>
    /// Routine di salvataggio che raccoglie e serializza tutti gli stati di gioco.
    /// </summary>
    /// <param name="slotId">Identificatore dello slot di salvataggio</param>
    private IEnumerator SaveGameRoutine(string slotId)
    {
        string path = GetSaveFilePath(slotId);
        Debug.Log($"💾 [Save] Salvataggio nello slot '{slotId}' ({path}).");

        // Crea nuovo contenitore dati di salvataggio
        SaveData data = new SaveData();

        // Salva la scena corrente
        Scene scene = SceneManager.GetActiveScene();
        data.currentSceneName = scene.name;

        // Salva tutti gli stati di gioco
        SavePlayerState(data);
        SaveInventoryState(data);
        SaveWorldState(data);
        SaveQuestState(data);
        SavePartyState(data); // NUOVO: Salva il party
        SaveEquipmentState(data); // NUOVO: Salva l'equipaggiamento

        // Serializza e scrive su file
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(path, json);

        Debug.Log("✅ [Save] Salvataggio completato.");
        yield break;
    }

    /// <summary>
    /// Avvia la procedura di caricamento asincrona.
    /// </summary>
    /// <param name="slotId">Identificatore dello slot da caricare</param>
    public void LoadGame(string slotId)
    {
        StartCoroutine(LoadGameRoutine(slotId));
    }

    /// <summary>
    /// Routine di caricamento che deserializza e ripristina tutti gli stati di gioco.
    /// </summary>
    /// <param name="slotId">Identificatore dello slot da caricare</param>
    private IEnumerator LoadGameRoutine(string slotId)
    {
        string path = GetSaveFilePath(slotId);
        Debug.Log($"📂 [Load] Caricamento slot '{slotId}' ({path})...");

        // Verifica esistenza file
        if (!File.Exists(path))
        {
            Debug.LogWarning("[GameSaveManager] Nessun file di salvataggio trovato.");
            yield break;
        }

        // Leggi e deserializza i dati
        string json = File.ReadAllText(path);
        SaveData data = JsonUtility.FromJson<SaveData>(json);

        if (data == null)
        {
            Debug.LogError("[GameSaveManager] Errore nel deserializzare il file di salvataggio.");
            yield break;
        }

        // Determina scena target (usa corrente se non specificata)
        string targetScene = string.IsNullOrEmpty(data.currentSceneName)
            ? SceneManager.GetActiveScene().name
            : data.currentSceneName;

        // Carica scena se necessario
        if (SceneManager.GetActiveScene().name != targetScene)
        {
            Debug.Log($"🌍 [Load] Cambio scena in '{targetScene}'.");
            AsyncOperation op = SceneManager.LoadSceneAsync(targetScene);
            while (!op.isDone)
            {
                yield return null;
            }
        }

        yield return null; // Attendi un frame per stabilizzazione scena

        // Ripristina tutti gli stati di gioco
        RestorePlayerState(data);
        RestoreWorldState(data);
        RestoreInventoryState(data);
        RestoreQuestState(data);
        RestorePartyState(data); // NUOVO: Ripristina il party
        RestoreEquipmentState(data); // NUOVO: Ripristina l'equipaggiamento

        // AGGIUNTO: Riattiva i sistemi di quest dopo il caricamento
        yield return StartCoroutine(ReactivateQuestSystems());

        yield return new WaitForSeconds(0.1f); // Delay per sicurezza
        ForceEquipmentRestore(); // Hook per eventuale ripristino equipaggiamento

        Debug.Log("✅ [Load] Caricamento completato.");
    }

    // ============================
    // PLAYER SAVE / LOAD
    // ============================

    /// <summary>
    /// Salva lo stato del player (posizione e rotazione).
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void SavePlayerState(SaveData data)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[GameSaveManager] Player non trovato, posizione non salvata.");
            return;
        }

        Transform t = player.transform;
        data.player.posX = t.position.x;
        data.player.posY = t.position.y;
        data.player.posZ = t.position.z;
        data.player.rotY = t.eulerAngles.y;

        Debug.Log($"[Save] Player position saved: {t.position}, rotY: {t.eulerAngles.y}");
    }

    /// <summary>
    /// Ripristina lo stato del player (posizione e rotazione).
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    public void RestorePlayerState(SaveData data)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[GameSaveManager] Player non trovato durante RestorePlayerState.");
            return;
        }

        Transform t = player.transform;
        t.position = new Vector3(data.player.posX, data.player.posY, data.player.posZ);
        t.rotation = Quaternion.Euler(0f, data.player.rotY, 0f);

        Debug.Log($"[Load] Player position restored: {t.position}, rotY: {data.player.rotY}");
    }

    // ============================
    // WORLD SAVE / LOAD
    // ============================

    /// <summary>
    /// Salva lo stato del mondo (oggetti spawnati).
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void SaveWorldState(SaveData data)
    {
        data.spawnedObjects.Clear();

        // Trova tutte le entità salvabili (incluse quelle disattivate)
        SaveableEntity[] entities = FindObjectsOfType<SaveableEntity>(true);

        foreach (var entity in entities)
        {
            // ✅ Escludi entità che non devono finire nel World Save (es. oggetti spawnati da missioni/grinding)
            if (entity != null && !entity.SaveInWorldState)
            {
                continue;
            }

            // Verifica che l'entità abbia identificatori validi
            if (string.IsNullOrWhiteSpace(entity.UniqueID) || string.IsNullOrWhiteSpace(entity.PrefabID))
            {
                continue;
            }

            Transform t = entity.transform;
            SpawnedObjectData s = new SpawnedObjectData
            {
                uniqueID = entity.UniqueID,
                prefabID = entity.PrefabID,
                posX = t.position.x,
                posY = t.position.y,
                posZ = t.position.z,
                rotY = t.eulerAngles.y,
                isActive = entity.gameObject.activeSelf
            };

            data.spawnedObjects.Add(s);
        }

        Debug.Log($"[Save] World state saved: {data.spawnedObjects.Count} objects");
    }

    /// <summary>
    /// Ripristina lo stato del mondo (respawn degli oggetti salvati).
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void RestoreWorldState(SaveData data)
    {
        // Distruggi tutte le entità salvabili esistenti
        SaveableEntity[] existingEntities = FindObjectsOfType<SaveableEntity>(true);
        foreach (var entity in existingEntities)
        {
            Destroy(entity.gameObject);
        }

        // Respawna le entità dai dati salvati
        foreach (var s in data.spawnedObjects)
        {
            GameObject prefab = null;

            // Recupera prefab dal database
            if (worldPrefabDatabase != null)
            {
                prefab = worldPrefabDatabase.GetPrefabByID(s.prefabID);
            }

            if (prefab == null)
            {
                Debug.LogWarning($"[Load] Prefab non trovato per prefabID: {s.prefabID}");
                continue;
            }

            // Istanzia e posiziona l'oggetto
            GameObject go = Instantiate(prefab);
            go.transform.position = new Vector3(s.posX, s.posY, s.posZ);
            go.transform.rotation = Quaternion.Euler(0f, s.rotY, 0f);
            go.SetActive(s.isActive);

            // Configura l'entità salvabile
            SaveableEntity se = go.GetComponent<SaveableEntity>();
            if (se != null)
            {
                se.ForceSetUniqueID(s.uniqueID);
                se.SetPrefabID(s.prefabID);
            }
        }

        Debug.Log($"[Load] World state restored: {data.spawnedObjects.Count} objects");
    }

    // ============================
    // INVENTORY SAVE / LOAD
    // ============================

    /// <summary>
    /// Salva lo stato dell'inventario del player.
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void SaveInventoryState(SaveData data)
    {
        if (PlayerInventory.Instance == null)
        {
            Debug.LogWarning("[GameSaveManager] PlayerInventory.Instance non trovato, inventario non salvato.");
            return;
        }

        data.playerInventory = PlayerInventory.Instance.GetSaveData();
        Debug.Log($"[Save] Inventory saved: {data.playerInventory?.items?.Count ?? 0} items");
    }

    /// <summary>
    /// Ripristina lo stato dell'inventario del player.
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void RestoreInventoryState(SaveData data)
    {
        if (PlayerInventory.Instance == null)
        {
            Debug.LogWarning("[GameSaveManager] PlayerInventory.Instance non trovato durante RestoreInventoryState.");
            return;
        }

        PlayerInventory.Instance.LoadFromSaveData(data.playerInventory);
        Debug.Log($"[Load] Inventory restored: {data.playerInventory?.items?.Count ?? 0} items");
    }

    // ============================
    // QUEST SAVE / LOAD
    // ============================

    /// <summary>
    /// Salva lo stato delle missioni/quest.
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void SaveQuestState(SaveData data)
    {
        if (QuestManager.Instance == null)
        {
            Debug.LogWarning("[GameSaveManager] QuestManager.Instance non trovato, quest non salvate.");
            return;
        }

        data.quests = QuestManager.Instance.GetAllQuestSaveData();
        Debug.Log($"[Save] Quest state saved: {data.quests?.Count ?? 0} quests");
    }

    /// <summary>
    /// Ripristina lo stato delle missioni/quest.
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void RestoreQuestState(SaveData data)
    {
        if (QuestManager.Instance == null)
        {
            Debug.LogWarning("[GameSaveManager] QuestManager.Instance non trovato durante RestoreQuestState.");
            return;
        }

        QuestManager.Instance.LoadAllQuestSaveData(data.quests);
        Debug.Log($"[Load] Quest state restored: {data.quests?.Count ?? 0} quests");
    }

    // ============================
    // PARTY SAVE / LOAD
    // ============================

    /// <summary>
    /// Salva lo stato del party (personaggi sbloccati e squadra attiva).
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void SavePartyState(SaveData data)
    {
        if (PartyManager.Instance == null)
        {
            Debug.LogWarning("[GameSaveManager] PartyManager.Instance non trovato, party non salvato.");
            return;
        }

        // Salva i membri attivi del party
        data.partyState.activePartyMembers = new List<CharacterSlot>(PartyManager.Instance.activeParty);
        data.partyState.currentActiveCharacter = PartyManager.Instance.activeCharacter;

        // Salva lo stato di sblocco, livello e XP di tutti i personaggi
        data.partyState.characterUnlocks.Clear();

        foreach (var character in PartyManager.Instance.allCharacters)
        {
            data.partyState.characterUnlocks.Add(new CharacterUnlockData
            {
                characterSlot = character.characterSlot,
                isUnlocked = character.isUnlocked,
                level = character.level,
                currentXp = character.currentXp
            });
        }

        Debug.Log($"[Save] Party state saved: {data.partyState.activePartyMembers.Count} active members, {data.partyState.characterUnlocks.Count} characters");
    }

    /// <summary>
    /// Ripristina lo stato del party.
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void RestorePartyState(SaveData data)
    {
        if (PartyManager.Instance == null)
        {
            Debug.LogWarning("[GameSaveManager] PartyManager.Instance non trovato durante RestorePartyState.");
            return;
        }

        // Ripristina lo stato di sblocco, livello ed XP di tutti i personaggi
        foreach (var unlockData in data.partyState.characterUnlocks)
        {
            var character = PartyManager.Instance.GetCharacterData(unlockData.characterSlot);
            if (character != null)
            {
                character.isUnlocked = unlockData.isUnlocked;
                character.level = unlockData.level;
                character.currentXp = unlockData.currentXp;

                // Ripristina le statistiche base in base al livello
                character.baseStats = LevelSystem.GetBaseStats(character.characterSlot, character.level);

                Debug.Log($"👤 Character restored: {character.characterName}, Unlocked: {character.isUnlocked}, Level: {character.level}, XP: {character.currentXp}");
            }
        }

        // Ripristina i membri attivi del party
        PartyManager.Instance.activeParty.Clear();
        foreach (var slot in data.partyState.activePartyMembers)
        {
            PartyManager.Instance.activeParty.Add(slot);
        }

        // Ripristina il personaggio attivo
        PartyManager.Instance.activeCharacter = data.partyState.currentActiveCharacter;

        // Aggiorna la lista attiva
        PartyManager.Instance.UpdateActiveParty();

        Debug.Log($"[Load] Party state restored: {PartyManager.Instance.activeParty.Count} active members");
    }

    // ============================
    // EQUIPMENT SAVE / LOAD
    // ============================

    /// <summary>
    /// Salva lo stato dell'equipaggiamento.
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void SaveEquipmentState(SaveData data)
    {
        var equipmentSystem = EquipmentSystem.Instance;
        if (equipmentSystem == null || equipmentSystem.equippedItems == null)
        {
            Debug.LogWarning("[GameSaveManager] EquipmentSystem non trovato, equipaggiamento non salvato.");
            return;
        }

        data.equipmentState.equippedItems.Clear();

        foreach (var characterEntry in equipmentSystem.equippedItems)
        {
            foreach (var slotEntry in characterEntry.Value)
            {
                if (slotEntry.Value != null)
                {
                    data.equipmentState.equippedItems.Add(new EquipmentSlotSaveData
                    {
                        characterSlot = characterEntry.Key,
                        equipmentSlot = slotEntry.Key,
                        itemUniqueID = slotEntry.Value.uniqueID
                    });
                }
            }
        }

        Debug.Log($"[Save] Equipment state saved: {data.equipmentState.equippedItems.Count} equipped items");
    }

    /// <summary>
    /// Ripristina lo stato dell'equipaggiamento.
    /// </summary>
    /// <param name="data">Contenitore dati di salvataggio</param>
    private void RestoreEquipmentState(SaveData data)
    {
        var equipmentSystem = EquipmentSystem.Instance;
        if (equipmentSystem == null)
        {
            Debug.LogWarning("[GameSaveManager] EquipmentSystem non trovato durante RestoreEquipmentState.");
            return;
        }

        Debug.Log($"🔧 [GameSaveManager] Restoring equipment: {data.equipmentState.equippedItems.Count} slots");

        // DEBUG: Mostra tutti gli oggetti nell'inventario
        if (PlayerInventory.Instance != null)
        {
            Debug.Log($"📦 [GameSaveManager] Inventory has {PlayerInventory.Instance.items.Count} items:");
            foreach (var item in PlayerInventory.Instance.items)
            {
                Debug.Log($"   - {item.itemName} (UID: {item.uniqueID}, Equipped: {item.isEquipped}, To: {item.characterSlot})");
            }
        }

        // Pulisci tutti gli equipaggiamenti esistenti
        equipmentSystem.ClearAllEquipment();

        // Ripristina ogni slot di equipaggiamento salvato
        int restoredCount = 0;
        foreach (var slotData in data.equipmentState.equippedItems)
        {
            Debug.Log($"🔍 [GameSaveManager] Looking for item with UID: {slotData.itemUniqueID} for {slotData.characterSlot}.{slotData.equipmentSlot}");

            // Trova l'oggetto corrispondente nell'inventario
            var item = PlayerInventory.Instance?.GetItemByUniqueID(slotData.itemUniqueID);
            if (item != null)
            {
                // Equipaggia l'oggetto silenziosamente (senza triggerare eventi)
                bool success = equipmentSystem.EquipItemSilently(item, slotData.characterSlot, slotData.equipmentSlot);
                if (success)
                {
                    restoredCount++;
                    Debug.Log($"✅ [GameSaveManager] Restored equipment: {item.itemName} -> {slotData.characterSlot}.{slotData.equipmentSlot}");
                }
                else
                {
                    Debug.LogWarning($"⚠️ [GameSaveManager] Failed to equip {item.itemName} to {slotData.characterSlot}.{slotData.equipmentSlot}");
                }
            }
            else
            {
                // DEBUG più dettagliato: cerca anche per itemID o nome
                Debug.LogWarning($"⚠️ [GameSaveManager] Item with UID {slotData.itemUniqueID} not found in inventory");

                // Prova a cercare per altre proprietà se abbiamo dati nell'InventorySaveData
                if (data.playerInventory != null && data.playerInventory.items != null)
                {
                    var savedItem = data.playerInventory.items.Find(i => i.uniqueID == slotData.itemUniqueID);
                    if (savedItem != null)
                    {
                        Debug.Log($"📋 [GameSaveManager] Found in save data: {savedItem.itemName} (ID: {savedItem.itemID}) but not in loaded inventory");

                        // Cerca per itemID come fallback
                        var itemByID = PlayerInventory.Instance?.GetItemById(savedItem.itemID);
                        if (itemByID != null)
                        {
                            Debug.Log($"🔄 [GameSaveManager] Found by ID: {itemByID.itemName} (UID: {itemByID.uniqueID})");
                            // Aggiorna l'UID nel save data per riferimento futuro
                            slotData.itemUniqueID = itemByID.uniqueID;
                        }
                    }
                }
            }
        }

        // Aggiorna le statistiche di tutti i personaggi dopo il ripristino
        foreach (var characterSlot in equipmentSystem.equippedItems.Keys)
        {
            equipmentSystem.UpdateCharacterStats(characterSlot);
        }

        Debug.Log($"[Load] Equipment state restored: {restoredCount}/{data.equipmentState.equippedItems.Count} equipped items");
    }

    // ============================
    // POST-LOAD FIXES
    // ============================

    /// <summary>
    /// Routine post-caricamento per riattivare i sistemi di quest.
    /// </summary>
    private IEnumerator ReactivateQuestSystems()
    {
        yield return null;

        if (QuestManager.Instance == null)
        {
            yield break;
        }

        // Forza riattivazione di tutti i comportamenti delle quest
        QuestManager.Instance.ForceReactivateAllQuestBehaviours();

        yield return new WaitForSeconds(0.1f); // Delay per sicurezza

        // Aggiorna HUD delle quest se esiste (usando reflection per compatibilità)
        var hud = FindObjectOfType<SimpleQuestHUD>();
        if (hud != null)
        {
            var method = hud.GetType().GetMethod("DebugForceHUDUpdate");
            if (method != null) method.Invoke(hud, null);
        }
    }

    /// <summary>
    /// Hook di sicurezza per forzare il ripristino dell'equipaggiamento.
    /// </summary>
    private void ForceEquipmentRestore()
    {
        Debug.Log("🔄 Forzatura aggiornamento UI equipaggiamento...");

        // 1. Trova l'InventoryUI
        var inventoryUI = FindObjectOfType<InventoryUI>();
        if (inventoryUI != null)
        {
            inventoryUI.RefreshUI();
            inventoryUI.RefreshPartyData();
            Debug.Log("✅ InventoryUI aggiornato");
        }

        // 2. Aggiorna l'EquipmentSystem visualmente
        var equipmentSystem = EquipmentSystem.Instance;
        if (equipmentSystem != null)
        {
            // Aggiorna tutti i personaggi
            foreach (var characterSlot in equipmentSystem.equippedItems.Keys)
            {
                equipmentSystem.UpdateCharacterStats(characterSlot);
                Debug.Log($"📊 Statistiche aggiornate per UI: {characterSlot}");
            }
        }
    }
}