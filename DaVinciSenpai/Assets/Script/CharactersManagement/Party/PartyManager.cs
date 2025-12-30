// -----------------------------------------------------------------------------------------
// File: Script/CharactersManagement/Party/PartyManager.cs
// Version: 1.3.0 (Unified CharacterData + Level & XP support)
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;

public class PartyManager : MonoBehaviour
{
    public static PartyManager Instance { get; private set; }

    [Header("Character Portraits - Drag & Drop from Project")]
    public Sprite shitoPortrait;
    public Sprite vitruvianManPortrait;
    public Sprite ladyWithErminePortrait;
    public Sprite musicianPortrait;
    public Sprite monaLisaPortrait;

    [Header("All Characters (Master List)")]
    public List<CharacterData> allCharacters = new List<CharacterData>();

    [Header("Active Party Members (Slots only)")]
    public List<CharacterSlot> activeParty = new List<CharacterSlot>();

    [Header("Current Active Character")]
    public CharacterSlot activeCharacter = CharacterSlot.Shito;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // ✅ Popola lista personaggi se è vuota
            InitializeParty();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeParty()
    {
        // ✅ Inizializza tutti i personaggi con stats da LevelSystem e XP/Level persistenti
        allCharacters = new List<CharacterData>
        {
            new CharacterData {
                characterSlot = CharacterSlot.Shito,
                characterName = "Shito",
                portrait = shitoPortrait,
                level = 1,
                currentXp = 0,
                baseStats = LevelSystem.GetBaseStats(CharacterSlot.Shito, 1),
                isUnlocked = true
            },
            new CharacterData {
                characterSlot = CharacterSlot.Vitruvian_Man,
                characterName = "Vitruvian Man",
                portrait = vitruvianManPortrait,
                level = 1,
                currentXp = 0,
                baseStats = LevelSystem.GetBaseStats(CharacterSlot.Vitruvian_Man, 1),
                isUnlocked = false
            },
            new CharacterData {
                characterSlot = CharacterSlot.Lady_with_Ermine,
                characterName = "Lady with Ermine",
                portrait = ladyWithErminePortrait,
                level = 1,
                currentXp = 0,
                baseStats = LevelSystem.GetBaseStats(CharacterSlot.Lady_with_Ermine, 1),
                isUnlocked = false
            },
            new CharacterData {
                characterSlot = CharacterSlot.Musician,
                characterName = "Musician",
                portrait = musicianPortrait,
                level = 1,
                currentXp = 0,
                baseStats = LevelSystem.GetBaseStats(CharacterSlot.Musician, 1),
                isUnlocked = false
            },
            new CharacterData {
                characterSlot = CharacterSlot.Monna_Lisa,
                characterName = "Mona Lisa",
                portrait = monaLisaPortrait,
                level = 1,
                currentXp = 0,
                baseStats = LevelSystem.GetBaseStats(CharacterSlot.Monna_Lisa, 1),
                isUnlocked = false
            }
        };

        // ✅ equipmentStats già inizializzato in CharacterData (new CharacterStats()).
        // Qui lo resettiamo comunque per sicurezza/debug.
        foreach (var character in allCharacters)
        {
            character.equipmentStats = new CharacterStats();
            character.equipmentStats.DebugStats($"🔁 Reset iniziale equipment stats per {character.characterName}: ");
        }

        UpdateActiveParty();
        Debug.Log("✅ Party initialized with LevelSystem stats (HP, AGI, STR, MAG, ACC)");
    }

    // ===================================================
    // PARTY / UNLOCK
    // ===================================================

    public void UnlockCharacter(CharacterSlot characterSlot)
    {
        var character = GetCharacterData(characterSlot);
        if (character != null && !character.isUnlocked)
        {
            character.isUnlocked = true;
            UpdateActiveParty();
            Debug.Log($"🎉 Character unlocked: {character.characterName}");
        }
    }

    public void AddToParty(CharacterSlot characterSlot)
    {
        if (!activeParty.Contains(characterSlot))
        {
            activeParty.Add(characterSlot);
            Debug.Log($"👥 Added {characterSlot} to active party");
        }
    }

    public void RemoveFromParty(CharacterSlot characterSlot)
    {
        if (activeParty.Contains(characterSlot))
        {
            activeParty.Remove(characterSlot);
            Debug.Log($"👥 Removed {characterSlot} from active party");
        }
    }

    // ✅ Mantiene la lista activeParty allineata con gli sbloccati
    public void UpdateActiveParty()
    {
        activeParty.Clear();
        foreach (var character in allCharacters)
        {
            if (character.isUnlocked)
                activeParty.Add(character.characterSlot);
        }

        Debug.Log($"🔄 Active party updated: {activeParty.Count} members");
    }

    // ===================================================
    // DATA ACCESS
    // ===================================================

    public CharacterData GetCharacterData(CharacterSlot slot)
    {
        return allCharacters.Find(c => c.characterSlot == slot);
    }

    // ✅ Questo è quello che userà TemporarySceneManager / battaglia
    public List<CharacterData> GetActivePartyMembers()
    {
        List<CharacterData> activeMembers = new List<CharacterData>();
        foreach (var slot in activeParty)
        {
            var character = GetCharacterData(slot);
            if (character != null)
                activeMembers.Add(character);
        }
        return activeMembers;
    }

    // ===================================================
    // STATS / EQUIPMENT
    // ===================================================

    public void UpdateCharacterStats(CharacterSlot slot, CharacterStats newEquipmentStats)
    {
        var character = GetCharacterData(slot);
        if (character != null)
        {
            // ✅ Sostituzione completa delle stats equip
            character.equipmentStats = newEquipmentStats;

            character.equipmentStats.DebugStats($"📊 Equipment stats AGGIORNATE per {character.characterName}: ");
            character.TotalStats.DebugStats($"🎯 TOTALI - Statistiche finali per {character.characterName}: ");

            Debug.Log($"✅ Updated {character.characterName} equipment stats - SOSTITUZIONE COMPLETA");
        }
        else
        {
            Debug.LogError($"❌ Character data non trovato per {slot}.");
        }
    }

    public CharacterStats GetCharacterTotalStats(CharacterSlot slot)
    {
        var character = GetCharacterData(slot);
        if (character != null)
        {
            CharacterStats total = character.baseStats + character.equipmentStats;
            total.DebugStats($"🔢 Calcolo totale per {character.characterName}: ");
            return total;
        }
        return new CharacterStats();
    }

    public bool IsCharacterUnlocked(CharacterSlot slot)
    {
        var character = GetCharacterData(slot);
        return character?.isUnlocked ?? false;
    }

    // ===================================================
    // LEVEL & XP SYSTEM
    // ===================================================

    // ✅ XP a singolo personaggio + auto level up
    public void AddExperienceToCharacter(CharacterSlot slot, int xpAmount)
    {
        var character = GetCharacterData(slot);
        if (character == null)
        {
            Debug.LogError($"❌ AddExperienceToCharacter: character {slot} non trovato.");
            return;
        }

        if (xpAmount <= 0)
        {
            Debug.LogWarning($"⚠️ AddExperienceToCharacter: XP non valido ({xpAmount}) per {character.characterName}.");
            return;
        }

        int oldLevel = character.level;
        int oldXp = character.currentXp;

        character.currentXp += xpAmount;

        int newLevel = LevelSystem.GetLevelFromXp(character.currentXp);
        character.level = newLevel;

        Debug.Log($"✨ {character.characterName} guadagna {xpAmount} XP. Totale XP: {oldXp} → {character.currentXp}. Livello: {oldLevel} → {newLevel}");

        if (newLevel > oldLevel)
        {
            // ✅ aggiorna stats base dal LevelSystem
            character.baseStats = LevelSystem.GetBaseStats(character.characterSlot, newLevel);
            character.baseStats.DebugStats($"⬆️ LEVEL UP! Nuove base stats per {character.characterName} (Lv {newLevel}): ");
        }
    }

    // ✅ XP a tutti i membri attivi (fine battaglia)
    public void AddExperienceToActiveParty(int xpPerCharacter)
    {
        foreach (var slot in activeParty)
            AddExperienceToCharacter(slot, xpPerCharacter);
    }

    /// <summary>
    /// Salva lo stato corrente del party.
    /// </summary>
    /// <returns>PartySaveData con lo stato del party.</returns>
    public PartySaveData GetSaveData()
    {
        var saveData = new PartySaveData
        {
            activePartyMembers = new List<CharacterSlot>(activeParty),
            currentActiveCharacter = activeCharacter,
            characterUnlocks = new List<CharacterUnlockData>()
        };

        foreach (var character in allCharacters)
        {
            saveData.characterUnlocks.Add(new CharacterUnlockData
            {
                characterSlot = character.characterSlot,
                isUnlocked = character.isUnlocked,
                level = character.level,
                currentXp = character.currentXp
            });
        }

        return saveData;
    }

    /// <summary>
    /// Carica lo stato del party dai dati salvati.
    /// </summary>
    /// <param name="saveData">Dati del party da caricare.</param>
    public void LoadFromSaveData(PartySaveData saveData)
    {
        if (saveData == null)
        {
            Debug.LogWarning("⚠️ PartySaveData è null");
            return;
        }

        // Ripristina lo stato di sblocco, livello ed XP
        foreach (var unlockData in saveData.characterUnlocks)
        {
            var character = GetCharacterData(unlockData.characterSlot);
            if (character != null)
            {
                character.isUnlocked = unlockData.isUnlocked;
                character.level = unlockData.level;
                character.currentXp = unlockData.currentXp;

                // Ripristina le statistiche base in base al livello
                character.baseStats = LevelSystem.GetBaseStats(character.characterSlot, character.level);
            }
        }

        // Ripristina i membri attivi
        activeParty.Clear();
        foreach (var slot in saveData.activePartyMembers)
        {
            activeParty.Add(slot);
        }

        // Ripristina il personaggio attivo
        activeCharacter = saveData.currentActiveCharacter;

        // Aggiorna la lista attiva
        UpdateActiveParty();

        Debug.Log($"✅ Party loaded: {activeParty.Count} active members");
    }
}
