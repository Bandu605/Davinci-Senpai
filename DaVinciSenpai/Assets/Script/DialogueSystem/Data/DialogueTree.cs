// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Data/DialogueTree.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// ScriptableObject representing a complete dialogue tree structure.
/// Contains a collection of dialogue nodes and provides methods for navigation,
/// initialization, and validation of the dialogue flow.
/// </summary>
public class DialogueTree : ScriptableObject
{
    /// <summary>
    /// Unique identifier for the dialogue tree.
    /// </summary>
    public string treeID;

    /// <summary>
    /// Display name of the dialogue tree.
    /// </summary>
    public string treeName;

    /// <summary>
    /// Name of the NPC associated with this dialogue tree.
    /// </summary>
    public string npcName;

    /// <summary>
    /// List of all dialogue nodes contained in this tree.
    /// </summary>
    public List<DialogueNode> nodes = new List<DialogueNode>();

    /// <summary>
    /// Dictionary for efficient node lookup by nodeID.
    /// </summary>
    private Dictionary<string, DialogueNode> nodeDictionary;

    /// <summary>
    /// Flag indicating whether the dialogue tree has been initialized.
    /// </summary>
    private bool isInitialized = false;

    /// <summary>
    /// Initializes the dialogue tree by building the node dictionary.
    /// Handles duplicate nodeIDs with warning messages.
    /// </summary>
    /// <param name="force">If true, forces reinitialization even if already initialized.</param>
    public void Initialize(bool force = false)
    {
        if (isInitialized && !force) return;

        nodeDictionary = new Dictionary<string, DialogueNode>();
        foreach (var node in nodes)
        {
            if (node != null && !string.IsNullOrEmpty(node.nodeID))
            {
                if (nodeDictionary.ContainsKey(node.nodeID))
                {
                    Debug.LogWarning($"⚠️ Duplicate nodeID: {node.nodeID} in tree: {treeName}");
                }
                else
                {
                    nodeDictionary[node.nodeID] = node;
                }
            }
        }
        isInitialized = true;
    }

    /// <summary>
    /// Ensures the dialogue tree is initialized before performing operations.
    /// Calls Initialize(true) if the tree is not yet initialized.
    /// </summary>
    private void EnsureInitialized()
    {
        if (!isInitialized || nodeDictionary == null)
        {
            Initialize(true);
        }
    }

    /// <summary>
    /// Retrieves the starting node of the dialogue tree.
    /// Priority is given to nodes with ID "node_start", then to the first displayable node.
    /// </summary>
    /// <returns>The starting DialogueNode, or null if no valid start node exists.</returns>
    public DialogueNode GetStartNode()
    {
        EnsureInitialized();

        // First, try to find the designated start node
        foreach (var node in nodes)
        {
            if (node.nodeID == "node_start" && node.CanDisplay())
            {
                return node;
            }
        }

        // If no designated start node is found, return the first displayable node
        foreach (var node in nodes)
        {
            if (node.CanDisplay())
            {
                return node;
            }
        }

        // Fallback: return the first node in the list, or null if empty
        return nodes.Count > 0 ? nodes[0] : null;
    }

    /// <summary>
    /// Retrieves a specific dialogue node by its unique identifier.
    /// </summary>
    /// <param name="nodeID">The unique identifier of the node to retrieve.</param>
    /// <returns>The DialogueNode with the specified ID, or null if not found.</returns>
    public DialogueNode GetNode(string nodeID)
    {
        EnsureInitialized();
        return nodeDictionary.ContainsKey(nodeID) ? nodeDictionary[nodeID] : null;
    }

    /// <summary>
    /// Determines whether the dialogue tree can be started.
    /// Checks if a valid starting node exists and is displayable.
    /// </summary>
    /// <returns>True if the dialogue tree has a valid starting node, otherwise false.</returns>
    public bool CanStart()
    {
        var startNode = GetStartNode();
        return startNode?.CanDisplay() ?? false;
    }

    /// <summary>
    /// Validates the integrity of the dialogue tree structure.
    /// Checks for invalid node references in nextNodeID and choice targetNodeID fields.
    /// Logs warnings for any broken references found.
    /// </summary>
    public void Validate()
    {
        EnsureInitialized();
        foreach (var node in nodes)
        {
            // Validate direct next node references
            if (!string.IsNullOrEmpty(node.nextNodeID) && !nodeDictionary.ContainsKey(node.nextNodeID))
            {
                Debug.LogWarning($"⚠️ Invalid nextNodeID in {node.nodeID}: {node.nextNodeID}");
            }

            // Validate choice target node references
            foreach (var choice in node.choices)
            {
                if (!string.IsNullOrEmpty(choice.targetNodeID) && !nodeDictionary.ContainsKey(choice.targetNodeID))
                {
                    Debug.LogWarning($"⚠️ Invalid targetNodeID in choice {choice.choiceID}: {choice.targetNodeID}");
                }
            }
        }
    }
}