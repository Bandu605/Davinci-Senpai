// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Interfaces/ILootable.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Interface for objects that can drop loot when triggered (monsters, chests, etc.)
/// </summary>
public interface ILootable
{
    /// <summary>
    /// Triggers the loot drop process
    /// </summary>
    void DropLoot();

    /// <summary>
    /// Gets the loot table configuration
    /// </summary>
    LootTable GetLootTable();

    /// <summary>
    /// Gets the drop position and radius
    /// </summary>
    DropZone GetDropZone();
}