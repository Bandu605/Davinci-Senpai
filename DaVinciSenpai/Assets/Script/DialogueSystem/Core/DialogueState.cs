// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Core/DialogueState.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using System.Collections.Generic;

/// <summary>
/// Serializable data structure representing the persistent state of dialogue progression.
/// Tracks visited nodes, dialogue progress metrics, and current dialogue position.
/// Enables dialogue continuity across game sessions and scene transitions.
/// </summary>
/// <remarks>
/// This class is designed for serialization with Unity's JSON or binary serialization systems.
/// Maintains separate state from DialogueManager for persistence and save/load functionality.
/// </remarks>
[System.Serializable]
public class DialogueState
{
    /// <summary>
    /// Unique identifier of the currently active dialogue tree.
    /// Null or empty if no dialogue is currently active.
    /// </summary>
    public string currentTreeID;

    /// <summary>
    /// Unique identifier of the current node within the active dialogue tree.
    /// Null or empty if no node is currently active.
    /// </summary>
    public string currentNodeID;

    /// <summary>
    /// Dictionary tracking which dialogue nodes have been visited by the player.
    /// Key: Node ID, Value: True if node has been visited.
    /// </summary>
    public Dictionary<string, bool> visitedNodes = new Dictionary<string, bool>();

    /// <summary>
    /// Dictionary storing numerical progress metrics for dialogue sequences.
    /// Key: Progress identifier, Value: Current progress value.
    /// </summary>
    public Dictionary<string, int> dialogueProgress = new Dictionary<string, int>();

    /// <summary>
    /// Marks a dialogue node as visited in the dialogue state.
    /// </summary>
    /// <param name="nodeID">Unique identifier of the node to mark as visited.</param>
    /// <remarks>
    /// Used to track player progression through dialogue trees.
    /// Enables conditional dialogue based on previous node visits.
    /// </remarks>
    public void MarkNodeVisited(string nodeID)
    {
        visitedNodes[nodeID] = true;
    }

    /// <summary>
    /// Checks if a specific dialogue node has been visited by the player.
    /// </summary>
    /// <param name="nodeID">Unique identifier of the node to check.</param>
    /// <returns>True if the node has been visited, false otherwise.</returns>
    /// <remarks>
    /// Useful for creating dialogue branches that change based on player's previous choices.
    /// </remarks>
    public bool HasVisitedNode(string nodeID)
    {
        return visitedNodes.ContainsKey(nodeID) && visitedNodes[nodeID];
    }

    /// <summary>
    /// Sets a numerical progress value for a specific dialogue progression key.
    /// </summary>
    /// <param name="key">Unique identifier for the progress metric.</param>
    /// <param name="value">Numerical value to assign to the progress metric.</param>
    /// <remarks>
    /// Used to track multi-step dialogue sequences or conditional progression counters.
    /// Examples: "quest_dialogue_step", "persuasion_attempts", "favor_points".
    /// </remarks>
    public void SetProgress(string key, int value)
    {
        dialogueProgress[key] = value;
    }

    /// <summary>
    /// Retrieves the current progress value for a specific dialogue progression key.
    /// </summary>
    /// <param name="key">Unique identifier for the progress metric.</param>
    /// <returns>Current progress value, or 0 if the key doesn't exist.</returns>
    /// <remarks>
    /// Provides default value of 0 for uninitialized progress keys.
    /// </remarks>
    public int GetProgress(string key)
    {
        return dialogueProgress.ContainsKey(key) ? dialogueProgress[key] : 0;
    }
}