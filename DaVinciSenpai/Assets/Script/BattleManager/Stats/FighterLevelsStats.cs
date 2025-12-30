// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Stats/FighterLevelsStats.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;

/// <summary>
/// Manages fighter stats across different experience levels.
/// Stores a collection of Stat objects, each representing a level, and tracks current level progression.
/// </summary>
public class FighterLevelsStats
{
    // ===== PRIVATE FIELDS =====
    /// <summary>List of Stat objects, each representing stats for a specific level.</summary>
    private List<Stat> stats = new List<Stat>();

    /// <summary>Current level of the fighter (0-based or 1-based depending on context).</summary>
    private int currentLevel = 0;

    // ===== PUBLIC PROPERTIES =====

    /// <summary>Gets or sets the current level of the fighter.</summary>
    public int CurrentLevel { get => currentLevel; set => currentLevel = value; }

    /// <summary>Gets the maximum available level (total number of stat entries).</summary>
    public int MaxLevel { get => stats.Count; }

    // ===== LEVEL MANAGEMENT =====

    /// <summary>
    /// Adds a new level with associated stats to the collection.
    /// </summary>
    /// <param name="stat">Stat object containing attributes for the new level.</param>
    public void addLevel(Stat stat)
    {
        stats.Add(stat);
    }

    /// <summary>
    /// Increases the current level by one, if not already at maximum level.
    /// </summary>
    public void increaseLevel()
    {
        if (currentLevel == stats.Count)
            return;
        currentLevel++;
    }

    // ===== STAT RETRIEVAL =====

    /// <summary>
    /// Retrieves the Stat object for a specific level.
    /// </summary>
    /// <param name="level">Level to retrieve stats for (1-based).</param>
    /// <returns>Stat object for the requested level, or null if level is invalid.</returns>
    public Stat GetStats(int level)
    {
        if (stats == null)
            return null;
        if (level > stats.Count || level < 1)
            return null;
        return stats[level - 1]; // Convert 1-based level to 0-based index
    }
}