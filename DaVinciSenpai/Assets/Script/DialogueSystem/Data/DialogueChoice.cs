// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Data/DialogueChoice.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Serializable data structure representing a player-selectable choice within a dialogue node.
/// Defines branching options in dialogue trees with visual customization and conditional display.
/// Supports conditional logic, event execution, and hierarchical dialogue navigation.
/// </summary>
/// <remarks>
/// Each choice can lead to different dialogue nodes, creating branching narrative paths.
/// Choices can be visually styled, conditionally hidden, and trigger events upon selection.
/// </remarks>
[System.Serializable]
public class DialogueChoice
{
    /// <summary>
    /// Unique identifier for the choice within the dialogue tree.
    /// Used for internal reference and debugging purposes.
    /// </summary>
    public string choiceID;

    /// <summary>
    /// Display text shown to the player for this choice option.
    /// Should be concise and clearly indicate the consequence of selection.
    /// </summary>
    public string choiceText;

    /// <summary>
    /// Optional additional information shown on hover or as a tooltip.
    /// Provides context, hints, or consequences of selecting this choice.
    /// </summary>
    public string tooltipText;

    /// <summary>
    /// Identifier of the dialogue node to transition to when this choice is selected.
    /// If empty or null, dialogue ends after this choice selection.
    /// </summary>
    public string targetNodeID;

    /// <summary>
    /// Visual styling color for the choice button to indicate type or consequence.
    /// Defaults to Normal color for standard dialogue options.
    /// </summary>
    public ChoiceColor choiceColor = ChoiceColor.Normal;

    /// <summary>
    /// List of conditions that must be satisfied for this choice to be displayed to the player.
    /// Empty list means choice is always available (unless explicitly hidden).
    /// </summary>
    public List<DialogueCondition> conditions = new List<DialogueCondition>();

    /// <summary>
    /// List of events triggered immediately when this choice is selected by the player.
    /// Executed before transitioning to the target node.
    /// </summary>
    public List<DialogueEvent> events = new List<DialogueEvent>();

    /// <summary>
    /// Determines whether this choice should be displayed based on its conditions.
    /// </summary>
    /// <returns>True if all conditions evaluate to true, false otherwise.</returns>
    /// <remarks>
    /// Conditions are evaluated in order; first false condition stops evaluation.
    /// Used by dialogue UI systems to dynamically show/hide choice options.
    /// </remarks>
    public bool CanDisplay()
    {
        foreach (var condition in conditions)
        {
            if (!condition.Evaluate()) return false;
        }
        return true;
    }
}

/// <summary>
/// Enumeration defining visual color styles for dialogue choice buttons.
/// Provides visual feedback about choice type, consequence, or importance.
/// </summary>
public enum ChoiceColor
{
    /// <summary>
    /// Standard choice with neutral consequences.
    /// Typically displayed with default UI styling.
    /// </summary>
    Normal,

    /// <summary>
    /// Positive or beneficial choice.
    /// Often indicates helpful, generous, or morally good options.
    /// </summary>
    Positive,

    /// <summary>
    /// Negative or harmful choice.
    /// Often indicates aggressive, selfish, or morally questionable options.
    /// </summary>
    Negative,

    /// <summary>
    /// Special or unusual choice.
    /// Used for unique story moments, secrets, or special interactions.
    /// </summary>
    Special,

    /// <summary>
    /// Quest-related choice.
    /// Indicates options that advance or relate to active quests.
    /// </summary>
    Quest
}

/// <summary>
/// Enumeration defining functional types of dialogue nodes.
/// Determines how the dialogue system processes and displays each node.
/// </summary>
public enum DialogueNodeType
{
    /// <summary>
    /// Standard dialogue node containing character speech and continuation options.
    /// Most common node type for narrative progression.
    /// </summary>
    Dialogue,

    /// <summary>
    /// Question node presenting multiple choices for player selection.
    /// Branches dialogue based on player decisions.
    /// </summary>
    Question,

    /// <summary>
    /// Quest-specific node for quest-related dialogue and updates.
    /// May trigger quest progression or completion events.
    /// </summary>
    Quest,

    /// <summary>
    /// Action node that executes events without requiring player response.
    /// Used for cinematic moments, environmental changes, or automatic progression.
    /// </summary>
    Action
}