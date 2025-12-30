// -----------------------------------------------------------------------------------------
// File: Script/LevelSystem/LevelUp/CharacterProgression.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// ScriptableObject that defines character progression data across multiple levels.
/// Contains stat growth curves and level-up requirements for RPG characters.
/// Used by the leveling system to determine stat increases per character level.
/// </summary>
[CreateAssetMenu(menuName = "RPG/Character/Progression")]
public class CharacterProgression : ScriptableObject
{
    /// <summary>
    /// Unique identifier for the character this progression data belongs to.
    /// Should match the character's ID in other systems (e.g., CharacterSlot).
    /// </summary>
    public string characterId;

    /// <summary>
    /// Array of level-specific stat configurations for the character.
    /// Each entry defines the stats and requirements for a particular level.
    /// </summary>
    public LevelStats[] levels;

    /// <summary>
    /// Retrieves the stat configuration for a specific character level.
    /// </summary>
    /// <param name="level">The character level to get stats for.</param>
    /// <returns>The LevelStats for the specified level, or the highest available level if not found.</returns>
    public LevelStats GetStatsForLevel(int level)
    {
        foreach (var ls in levels)
        {
            if (ls.level == level)
                return ls;
        }

        return levels.Length > 0 ? levels[levels.Length - 1] : null;
    }
}