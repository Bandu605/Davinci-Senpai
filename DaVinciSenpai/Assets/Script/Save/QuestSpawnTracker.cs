// -----------------------------------------------------------------------------------------
// File: Script/Save/QuestSpawnTracker.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Tracks and manages GameObject spawns associated with specific quests.
/// Provides centralized control over dynamically spawned quest-related objects
/// to prevent accumulation and ensure proper cleanup between sessions.
/// Implements the Singleton pattern for global access.
/// </summary>
public class QuestSpawnTracker : MonoBehaviour
{
    /// <summary>
    /// Singleton instance of QuestSpawnTracker.
    /// Provides global access to the spawn tracking system.
    /// </summary>
    public static QuestSpawnTracker Instance { get; private set; }

    /// <summary>
    /// Dictionary mapping quest IDs to lists of spawned GameObjects.
    /// Used to track and manage all quest-related spawns in the scene.
    /// </summary>
    private Dictionary<string, List<GameObject>> questSpawns = new Dictionary<string, List<GameObject>>();

    /// <summary>
    /// Initializes the singleton instance and ensures persistence across scene loads.
    /// Called when the GameObject is first instantiated.
    /// </summary>
    private void Awake()
    {
        // Singleton pattern implementation
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Debug.Log("🎯 QuestSpawnTracker initialized");
    }

    /// <summary>
    /// Registers a spawned GameObject as associated with a specific quest.
    /// This allows for centralized tracking and management of quest-related objects.
    /// </summary>
    /// <param name="questID">Unique identifier of the quest.</param>
    /// <param name="spawnedObject">The GameObject that was spawned for this quest.</param>
    public void RegisterQuestSpawn(string questID, GameObject spawnedObject)
    {
        // Create a new list if this quest doesn't have any registered spawns yet
        if (!questSpawns.ContainsKey(questID))
        {
            questSpawns[questID] = new List<GameObject>();
        }

        // Add the object to the quest's spawn list if not already present
        if (!questSpawns[questID].Contains(spawnedObject))
        {
            questSpawns[questID].Add(spawnedObject);
            Debug.Log($"📝 Registered spawn for quest {questID}: {spawnedObject.name}");
        }
    }

    /// <summary>
    /// Clears all spawned objects associated with a specific quest.
    /// Destroys the GameObjects and removes them from tracking.
    /// </summary>
    /// <param name="questID">Unique identifier of the quest to clear spawns for.</param>
    public void ClearQuestSpawns(string questID)
    {
        if (questSpawns.ContainsKey(questID))
        {
            Debug.Log($"🗑️ Removing {questSpawns[questID].Count} spawned objects from {questID}");

            // Destroy all GameObjects in the quest's spawn list
            foreach (var obj in questSpawns[questID])
            {
                if (obj != null)
                {
                    Destroy(obj);
                }
            }

            // Clear the list and remove the quest entry from the dictionary
            questSpawns[questID].Clear();
            questSpawns.Remove(questID);
        }
    }

    /// <summary>
    /// Retrieves a copy of all spawned GameObjects for a specific quest.
    /// </summary>
    /// <param name="questID">Unique identifier of the quest.</param>
    /// <returns>A new list containing all spawned GameObjects for the quest.</returns>
    public List<GameObject> GetQuestSpawns(string questID)
    {
        if (questSpawns.ContainsKey(questID))
        {
            // Return a copy to prevent external modification of the internal list
            return new List<GameObject>(questSpawns[questID]);
        }
        return new List<GameObject>();
    }

    /// <summary>
    /// Checks if a quest has any active spawned objects.
    /// </summary>
    /// <param name="questID">Unique identifier of the quest.</param>
    /// <returns>True if the quest has registered spawns, false otherwise.</returns>
    public bool HasQuestSpawns(string questID)
    {
        return questSpawns.ContainsKey(questID) && questSpawns[questID].Count > 0;
    }

    /// <summary>
    /// Clears all spawned objects for all quests.
    /// Useful for resetting the game state or ending a session.
    /// </summary>
    public void ClearAllQuestSpawns()
    {
        // Create a copy of keys to avoid modification during iteration
        var keys = new List<string>(questSpawns.Keys);

        foreach (var questID in keys)
        {
            ClearQuestSpawns(questID);
        }
        Debug.Log("🗑️ All quest spawns have been cleared");
    }

    /// <summary>
    /// Destroys all tracked spawned objects and clears the tracking dictionary.
    /// More aggressive cleanup than ClearAllQuestSpawns.
    /// </summary>
    public void DestroyAllQuestSpawns()
    {
        // Destroy all GameObjects in the tracking system
        foreach (var kvp in questSpawns)
        {
            foreach (var obj in kvp.Value)
            {
                if (obj != null)
                {
                    Destroy(obj);
                }
            }
        }

        // Clear the entire dictionary
        questSpawns.Clear();
        Debug.Log("💥 Destroyed all quest spawns");
    }

    // ============================================================================
    // DEBUG AND EDITOR UTILITIES
    // ============================================================================

    /// <summary>
    /// Debug method to display current quest spawn tracking state in the console.
    /// Provides detailed information about all tracked spawns.
    /// Can be called from Unity's Context Menu.
    /// </summary>
    [ContextMenu("Debug Quest Spawns")]
    public void DebugQuestSpawns()
    {
        Debug.Log("=== 🎯 QUEST SPAWN TRACKER DEBUG ===");
        Debug.Log($"Total quests with spawns: {questSpawns.Count}");

        // Iterate through all quests and display their spawn information
        foreach (var kvp in questSpawns)
        {
            Debug.Log($"Quest: {kvp.Key} - Spawns: {kvp.Value.Count}");

            int active = 0;
            foreach (var obj in kvp.Value)
            {
                if (obj != null)
                {
                    active++;
                    Debug.Log($"  - {obj.name} at {obj.transform.position}");
                }
                else
                {
                    Debug.Log($"  - [DESTROYED]");
                }
            }
            Debug.Log($"  Active objects: {active}/{kvp.Value.Count}");
        }
    }

    /// <summary>
    /// Cleans up the singleton reference when the GameObject is destroyed.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}