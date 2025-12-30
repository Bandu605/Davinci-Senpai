// -----------------------------------------------------------------------------------------
// File: Script/Inventory/System/CharacterUnlockSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Sistema centralizzato per la gestione dello sblocco dei personaggi del party.
/// Implementa pattern Singleton e fornisce API per sblocchi tramite vari metodi (storia, quest, oggetti).
/// </summary>
/// <remarks>
/// Coordina con PartyManager per la gestione dello stato e con InventoryUI per l'aggiornamento della visualizzazione.
/// Supporta diverse fonti di sblocco per flessibilità di design narrativo.
/// </remarks>
public class CharacterUnlockSystem : MonoBehaviour
{
    /// <summary>
    /// Istanza Singleton del sistema di sblocco personaggi
    /// </summary>
    public static CharacterUnlockSystem Instance { get; private set; }

    /// <summary>
    /// Inizializza il Singleton e rende persistente l'oggetto tra le scene
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("✅ CharacterUnlockSystem initialized");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ===================================
    // PUBLIC API METHODS
    // ===================================

    /// <summary>
    /// Verifica se un personaggio specifico è attualmente sbloccato
    /// </summary>
    /// <param name="characterSlot">Slot del personaggio da verificare</param>
    /// <returns>True se il personaggio è sbloccato, False altrimenti</returns>
    public bool IsCharacterUnlocked(CharacterSlot characterSlot)
    {
        if (PartyManager.Instance != null)
        {
            return PartyManager.Instance.IsCharacterUnlocked(characterSlot);
        }
        Debug.LogWarning("⚠️ PartyManager.Instance is null - cannot check unlock status");
        return false;
    }

    /// <summary>
    /// Sblocca un personaggio attraverso eventi narrativi o dialoghi
    /// </summary>
    /// <param name="characterSlot">Personaggio da sbloccare</param>
    /// <remarks>
    /// Metodo principale per sblocchi narrativi, aggiorna automaticamente l'UI
    /// </remarks>
    public void UnlockCharacterThroughStory(CharacterSlot characterSlot)
    {
        if (PartyManager.Instance != null)
        {
            PartyManager.Instance.UnlockCharacter(characterSlot);

            // Notifica l'InventoryUI per aggiornare la visualizzazione
            var inventoryUI = FindAnyObjectByType<InventoryUI>();
            if (inventoryUI != null)
            {
                inventoryUI.RefreshPartyData();
            }

            ShowUnlockNotification(characterSlot);
            Debug.Log($"🎉 Story unlock: {characterSlot}");
        }
        else
        {
            Debug.LogError("❌ PartyManager.Instance is null - cannot unlock character");
        }
    }

    /// <summary>
    /// Sblocca un personaggio come ricompensa per il completamento di una quest
    /// </summary>
    /// <param name="questId">Identificativo univoco della quest completata</param>
    /// <param name="characterSlot">Personaggio da sbloccare</param>
    public void UnlockCharacterThroughQuest(string questId, CharacterSlot characterSlot)
    {
        if (PartyManager.Instance != null)
        {
            PartyManager.Instance.UnlockCharacter(characterSlot);
            ShowUnlockNotification(characterSlot);
            Debug.Log($"🎉 Quest unlock: {characterSlot} from quest {questId}");
        }
        else
        {
            Debug.LogError("❌ PartyManager.Instance is null - cannot unlock character");
        }
    }

    /// <summary>
    /// Sblocca un personaggio utilizzando un oggetto specifico dell'inventario
    /// </summary>
    /// <param name="itemId">ID dell'oggetto che sblocca il personaggio</param>
    /// <remarks>
    /// Utilizza la mappatura interna per associare oggetti a personaggi
    /// </remarks>
    public void UnlockCharacterThroughItem(int itemId)
    {
        CharacterSlot characterToUnlock = GetCharacterFromItem(itemId);

        if (characterToUnlock != CharacterSlot.None && PartyManager.Instance != null)
        {
            PartyManager.Instance.UnlockCharacter(characterToUnlock);
            ShowUnlockNotification(characterToUnlock);
            Debug.Log($"🎉 Item unlock: {characterToUnlock} with item {itemId}");
        }
        else if (characterToUnlock == CharacterSlot.None)
        {
            Debug.LogWarning($"⚠️ Item {itemId} does not unlock any character");
        }
    }

    // ===================================
    // PRIVATE HELPER METHODS
    // ===================================

    /// <summary>
    /// Mappa gli ID oggetto ai personaggi corrispondenti per sblocchi tramite oggetti
    /// </summary>
    /// <param name="itemId">ID dell'oggetto da mappare</param>
    /// <returns>Slot del personaggio associato, o CharacterSlot.None se nessuna associazione</returns>
    private CharacterSlot GetCharacterFromItem(int itemId)
    {
        return itemId switch
        {
            6001 => CharacterSlot.Lady_with_Ermine,
            6002 => CharacterSlot.Musician,
            6003 => CharacterSlot.Monna_Lisa,
            _ => CharacterSlot.None
        };
    }

    /// <summary>
    /// Gestisce la visualizzazione delle notifiche di sblocco personaggio
    /// </summary>
    /// <param name="characterSlot">Personaggio appena sbloccato</param>
    private void ShowUnlockNotification(CharacterSlot characterSlot)
    {
        string characterName = characterSlot.ToString().Replace("_", " ");
        Debug.Log($"🔔 NOTIFICATION: {characterName} joined your party!");

        // TODO: Implementa UI di notifica
        // UIManager.Instance?.ShowNotification($"{characterName} has joined your party!");
    }

    // ===================================
    // DEBUG METHODS
    // ===================================

    /// <summary>
    /// Metodo di debug per testare lo sblocco di Lady with Ermine
    /// </summary>
    [ContextMenu("Test Unlock Lady")]
    public void TestUnlockLady()
    {
        UnlockCharacterThroughStory(CharacterSlot.Lady_with_Ermine);
    }

    /// <summary>
    /// Metodo di debug per testare lo sblocco di Musician
    /// </summary>
    [ContextMenu("Test Unlock Musician")]
    public void TestUnlockMusician()
    {
        UnlockCharacterThroughStory(CharacterSlot.Musician);
    }

    /// <summary>
    /// Metodo di debug per testare lo sblocco di Mona Lisa
    /// </summary>
    [ContextMenu("Test Unlock Mona Lisa")]
    public void TestUnlockMonaLisa()
    {
        UnlockCharacterThroughStory(CharacterSlot.Monna_Lisa);
    }

    /// <summary>
    /// Logga lo stato di sblocco di tutti i personaggi disponibili
    /// </summary>
    [ContextMenu("Debug All Characters Status")]
    public void DebugAllCharactersStatus()
    {
        Debug.Log("=== 👥 CHARACTER UNLOCK STATUS ===");

        if (PartyManager.Instance == null)
        {
            Debug.LogError("❌ PartyManager.Instance is null");
            return;
        }

        foreach (CharacterSlot slot in System.Enum.GetValues(typeof(CharacterSlot)))
        {
            if (slot == CharacterSlot.None) continue;

            bool isUnlocked = IsCharacterUnlocked(slot);
            string status = isUnlocked ? "✅ UNLOCKED" : "🔒 LOCKED";
            Debug.Log($"  {slot}: {status}");
        }
    }

    /// <summary>
    /// Sblocca tutti i personaggi per scopi di debug e testing
    /// </summary>
    [ContextMenu("Unlock All Characters")]
    public void UnlockAllCharacters()
    {
        Debug.Log("🔓 Unlocking all characters...");

        UnlockCharacterThroughStory(CharacterSlot.Vitruvian_Man);
        UnlockCharacterThroughStory(CharacterSlot.Lady_with_Ermine);
        UnlockCharacterThroughStory(CharacterSlot.Musician);
        UnlockCharacterThroughStory(CharacterSlot.Monna_Lisa);

        Debug.Log("✅ All characters unlocked!");
    }

    /// <summary>
    /// Resetta lo stato di sblocco di tutti i personaggi, mantenendo solo Shito come sbloccato
    /// </summary>
    [ContextMenu("Reset All Characters")]
    public void ResetAllCharacters()
    {
        Debug.Log("🔄 Resetting all character unlock status...");

        if (PartyManager.Instance != null)
        {
            foreach (var character in PartyManager.Instance.allCharacters)
            {
                // Mantieni solo Shito sbloccato
                if (character.characterSlot == CharacterSlot.Shito)
                {
                    character.isUnlocked = true;
                }
                else
                {
                    character.isUnlocked = false;
                }
            }

            // ✅ ORA FUNZIONA PERCHÉ UpdateActiveParty È PUBLIC
            PartyManager.Instance.UpdateActiveParty();
            Debug.Log("✅ All characters reset - only Shito is unlocked");
        }
    }
}