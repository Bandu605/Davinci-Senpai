using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Serialization;

[System.Serializable]
public class CharacterData
{
    [FormerlySerializedAs("CharacterSlot")]
    [FormerlySerializedAs("CharacterSlots")]
    public CharacterSlot characterSlot;

    public string characterName;

    [Header("Level / XP")]
    public int level = 1;

    // ✅ FIX: XP totale accumulata (necessaria al PartyManager per LevelSystem)
    public int currentXp = 0;

    [Header("Visuals")]
    public Sprite portrait;

    [Header("Base Stats (from LevelSystem)")]
    public CharacterStats baseStats;

    // ✅ FIX DEFINITIVO: evita null reference
    public CharacterStats equipmentStats = new CharacterStats();

    [Header("Unlock")]
    public bool isUnlocked = false;

    [Header("Abilities")]
    public List<AbilityData> characterAbilities = new List<AbilityData>();

    // Statistiche totali (base + equip)
    public CharacterStats TotalStats => baseStats + equipmentStats;
}
