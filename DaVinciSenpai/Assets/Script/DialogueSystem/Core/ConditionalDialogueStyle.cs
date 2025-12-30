// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Core/ConditionalDialogueExample.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Example implementation class for creating and managing conditional dialogue trees.
/// Demonstrates runtime creation of DialogueTree assets with conditions and events.
/// Primarily used as a development tool for prototyping dialogue systems.
/// </summary>
/// <remarks>
/// This class provides a ContextMenu method for easy dialogue tree generation in the Unity Editor.
/// Creates a complete dialogue structure with conditional branching and reward systems.
/// </remarks>
public class ConditionalDialogueExample : MonoBehaviour
{
    /// <summary>
    /// Creates a conditional dialogue tree through the Unity Editor ContextMenu.
    /// Generates a complete dialogue structure with quest completion conditions and reward events.
    /// </summary>
    /// <remarks>
    /// This method demonstrates a practical use case for the DialogueSystem,
    /// showing how to programmatically create complex dialogue trees with conditions and events.
    /// The created asset is automatically saved to the Assets/DialogueTrees folder.
    /// </remarks>
    [ContextMenu("Create Conditional Dialogue")]
    public void CreateConditionalDialogue()
    {
        // Create new DialogueTree instance
        DialogueTree conditionalTree = ScriptableObject.CreateInstance<DialogueTree>();
        conditionalTree.treeID = "leonardo_after_quest";
        conditionalTree.treeName = "Leonardo - After Quest";

        // Create main dialogue node for quest completion
        DialogueNode questComplete = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "Quest Completed",
            speakerName = "Leonardo",
            dialogueText = "Ah, hai trovato i materiali! Eccellente lavoro!",
            isEndNode = true
        };

        // Add quest completion condition
        DialogueCondition questCondition = new DialogueCondition
        {
            conditionType = ConditionType.QuestStatus,
            conditionKey = "leonardo_materials",
            conditionValue = "completed"
        };
        questComplete.conditions.Add(questCondition);

        // Add reward event for item granting
        DialogueEvent giveReward = new DialogueEvent
        {
            eventType = DialogueEventType.GiveItem,
            eventKey = "2101", // Sword ID (from ItemIDSystem)
            eventValue = "1"
        };
        questComplete.events.Add(giveReward);

        // Add node to tree and initialize
        conditionalTree.nodes.Add(questComplete);
        conditionalTree.Initialize();

        Debug.Log("✅ Conditional dialogue created!");

#if UNITY_EDITOR
        // Save asset only in Editor mode
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
        {
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");
        }
        UnityEditor.AssetDatabase.CreateAsset(conditionalTree, "Assets/DialogueTrees/Leonardo_AfterQuest.asset");
        UnityEditor.AssetDatabase.SaveAssets();
#endif
    }
}