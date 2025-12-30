// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Data/DialogueNode.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Serializable data structure representing a single node in a dialogue tree.
/// Contains all information needed to display dialogue, process choices, and trigger events.
/// Serves as the fundamental building block for branching narrative structures.
/// </summary>
/// <remarks>
/// Each node can represent character speech, player choices, quest updates, or automatic actions.
/// Nodes are linked together to create complex dialogue sequences with conditional branching.
/// </remarks>
[System.Serializable]
public class DialogueNode
{
    /// <summary>
    /// Unique identifier for the node within its dialogue tree.
    /// Used for node referencing, linking, and save/load operations.
    /// </summary>
    public string nodeID;

    /// <summary>
    /// Display name for the node in editor tools (not shown to player).
    /// Useful for organizing and identifying nodes during development.
    /// </summary>
    public string nodeName;

    /// <summary>
    /// Name of the character speaking in this node.
    /// Displayed in dialogue UI to identify the speaker.
    /// </summary>
    public string speakerName;

    /// <summary>
    /// Portrait image of the speaking character.
    /// Displayed alongside dialogue text for visual character identification.
    /// </summary>
    public Sprite speakerPortrait;

    /// <summary>
    /// The main dialogue text content spoken by the character.
    /// Supports rich text formatting for emphasis and styling.
    /// </summary>
    public string dialogueText;

    /// <summary>
    /// Voiceover audio clip to play when this node is displayed.
    /// Optional - if null, dialogue displays without voice audio.
    /// </summary>
    public AudioClip voiceClip;

    /// <summary>
    /// Identifier of the next node to automatically transition to after this node.
    /// If null or empty and isEndNode is false, requires player choice for continuation.
    /// </summary>
    public string nextNodeID;

    /// <summary>
    /// Whether this node represents the end of a dialogue sequence.
    /// If true, dialogue ends after this node unless overridden by events.
    /// </summary>
    public bool isEndNode;

    /// <summary>
    /// Functional type of the dialogue node.
    /// Determines how the node is processed and what UI elements are displayed.
    /// </summary>
    public DialogueNodeType nodeType = DialogueNodeType.Dialogue;

    /// <summary>
    /// Optional quest identifier for quest-related nodes.
    /// Used with questEventType to trigger specific quest updates.
    /// </summary>
    public string questID;

    /// <summary>
    /// Type of quest event to trigger when this node is processed.
    /// Only relevant for nodes with questID specified.
    /// </summary>
    public QuestEventType questEventType = QuestEventType.None;

    /// <summary>
    /// List of player choices available at this dialogue node.
    /// Empty for linear dialogue nodes that auto-advance or end.
    /// </summary>
    public List<DialogueChoice> choices = new List<DialogueChoice>();

    /// <summary>
    /// List of conditions that must be satisfied for this node to be displayed.
    /// If any condition evaluates to false, the node is skipped or alternative path is taken.
    /// </summary>
    public List<DialogueCondition> conditions = new List<DialogueCondition>();

    /// <summary>
    /// List of events triggered when this node is displayed and processed.
    /// Executed before presenting choices or auto-advancing to next node.
    /// </summary>
    public List<DialogueEvent> events = new List<DialogueEvent>();

    /// <summary>
    /// Determines whether this node should be displayed based on its conditions.
    /// </summary>
    /// <returns>True if all conditions evaluate to true, false otherwise.</returns>
    /// <remarks>
    /// Used by DialogueManager to determine valid dialogue paths.
    /// Conditions are evaluated in sequence; first failure stops evaluation.
    /// </remarks>
    public bool CanDisplay()
    {
        foreach (var condition in conditions)
        {
            if (!condition.Evaluate()) return false;
        }
        return true;
    }

    /// <summary>
    /// Filters and returns only the choices that are currently available to the player.
    /// </summary>
    /// <returns>List of DialogueChoice objects that satisfy their display conditions.</returns>
    /// <remarks>
    /// Used by dialogue UI to dynamically populate choice buttons.
    /// Ensures players only see choices that are contextually relevant.
    /// </remarks>
    public List<DialogueChoice> GetAvailableChoices()
    {
        List<DialogueChoice> availableChoices = new List<DialogueChoice>();
        foreach (var choice in choices)
        {
            if (choice.CanDisplay())
            {
                availableChoices.Add(choice);
            }
        }
        return availableChoices;
    }
}