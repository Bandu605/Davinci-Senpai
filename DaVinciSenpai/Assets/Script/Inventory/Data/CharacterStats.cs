// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/CharacterStats.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

[System.Serializable]
public class CharacterStats
{
    public int hp;
    public int agility;
    public int strength;
    public int magic;
    public int accuracy;

    public CharacterStats() { }

    public CharacterStats(int hp, int agility, int strength, int magic, int accuracy)
    {
        this.hp = hp;
        this.agility = agility;
        this.strength = strength;
        this.magic = magic;
        this.accuracy = accuracy;
    }

    // --- NEW CONSTRUCTOR ---
    /// <summary>
    /// Creates a new CharacterStats instance.
    /// </summary>
    public CharacterStats(CharacterStats charStats)
    {
        if (charStats == null) return;
        this.hp = charStats.hp;
        this.agility = charStats.agility;
        this.strength = charStats.strength;
        this.magic = charStats.magic;
        this.accuracy = charStats.accuracy;
    }
    // ---

    public static CharacterStats operator +(CharacterStats a, CharacterStats b)
    {
        return new CharacterStats(a.hp + b.hp, a.agility + b.agility, a.strength + b.strength, a.magic + b.magic, a.accuracy + b.accuracy);
    }

    public static CharacterStats operator -(CharacterStats a, CharacterStats b)
    {
        return new CharacterStats(a.hp - b.hp, a.agility - b.agility, a.strength - b.strength, a.magic - b.magic, a.accuracy - b.accuracy);
    }

    public void DebugStats(string prefix = "")
    {
        Debug.Log($"{prefix} HP: {hp}, AGI: {agility}, STR: {strength}, MAG: {magic}, ACC: {accuracy}");
    }

    public bool IsValid()
    {
        return hp >= 0 && agility >= 0 && strength >= 0 && magic >= 0 && accuracy >= 0;
    }

    public void Reset()
    {
        hp = 0;
        agility = 0;
        strength = 0;
        magic = 0;
        accuracy = 0;
    }

    public CharacterStats Clone()
    {
        return new CharacterStats(hp, agility, strength, magic, accuracy);
    }

    public void ApplyMultiplier(float multiplier)
    {
        hp = Mathf.RoundToInt(hp * multiplier);
        agility = Mathf.RoundToInt(agility * multiplier);
        strength = Mathf.RoundToInt(strength * multiplier);
        magic = Mathf.RoundToInt(magic * multiplier);
        accuracy = Mathf.RoundToInt(accuracy * multiplier);
    }
}
