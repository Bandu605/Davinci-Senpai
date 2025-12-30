// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Dialogues/MonnaLisaDialogue.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Dialogue creation utility for Monna Lisa encounter sequences.
/// Demonstrates complex dialogue tree construction with branching choices, character switching,
/// and quest integration.
/// Primarily used as an editor tool for prototyping narrative content.
/// </summary>
/// <remarks>
/// This class creates a multi-branch dialogue tree featuring Monna Lisa and supporting characters.
/// Shows advanced dialogue features including conditional choices, event triggers, and quest assignment.
/// </remarks>
public class MonnaLisaDialogue : MonoBehaviour
{
    [Header("Portrait Settings")]
    [Tooltip("Portrait sprite for Monna Lisa character dialogue")]
    [SerializeField] private Sprite monnaLisaPortrait;

    [Tooltip("Portrait sprite for Lady with Ermine character dialogue")]
    [SerializeField] private Sprite ladyPortrait;

    /// <summary>
    /// Creates a complete Monna Lisa dialogue tree through Unity Editor ContextMenu.
    /// Constructs a branching narrative with multiple characters, choices, and quest integration.
    /// </summary>
    /// <remarks>
    /// Creates a dialogue tree with 7 interconnected nodes featuring:
    /// - Multiple speaking characters with portrait switching
    /// - Branching player choices with different consequences
    /// - Quest assignment through dialogue events
    /// - Circular dialogue paths for additional information
    /// </remarks>
    [ContextMenu("Create Monna Lisa Dialogue")]
    public void CreateMonnaLisaDialogue()
    {
        // Create new DialogueTree instance
        DialogueTree dialogueTree = ScriptableObject.CreateInstance<DialogueTree>();
        dialogueTree.treeID = "monna_lisa_encounter";
        dialogueTree.treeName = "Monna Lisa - Trial";
        dialogueTree.npcName = "Monna Lisa";

        // Node 1: Initial Meeting
        DialogueNode startNode = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "Initial Meeting",
            speakerName = "Shito",
            dialogueText = "Monna Lisa. The Musician sent us. We need to know where Leonardo is.",
            nextNodeID = "node_monna_response"
        };

        // Node 2: Monna's Welcome
        DialogueNode monnaResponse = new DialogueNode
        {
            nodeID = "node_monna_response",
            nodeName = "Monna's Welcome",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "Oh, the disciple. Your brush is hungry for reality. You are not a painting, but you have entered the oil.",
            nextNodeID = "node_lady_impatient"
        };

        // Node 3: Lady Impatient
        DialogueNode ladyImpatient = new DialogueNode
        {
            nodeID = "node_lady_impatient",
            nodeName = "Lady Impatient",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "Don't evade him, Gioconda. Rac's chaos is distorting even this rural world!",
            nextNodeID = "node_monna_explanation"
        };

        // Node 4: Monna's Explanation (NODE WITH CHOICES)
        DialogueNode monnaExplanation = new DialogueNode
        {
            nodeID = "node_monna_explanation",
            nodeName = "Monna's Explanation",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "You are impatient, Lady. The world is saved only when the heart is ready. I can see the truth...",
            nodeType = DialogueNodeType.Question
        };

        // Choices for node 4
        DialogueChoice choicePrice = new DialogueChoice
        {
            choiceID = "choice_price",
            choiceText = "What is the price of this vision? What must we do?",
            targetNodeID = "node_ritual_requirements",
            choiceColor = ChoiceColor.Quest
        };

        DialogueChoice choiceSfumato = new DialogueChoice
        {
            choiceID = "choice_sfumato",
            choiceText = "Your smile... They say it reflects the 'moti dell'anima'. How does Sfumato relate to this world?",
            targetNodeID = "node_sfumato_explanation",
            choiceColor = ChoiceColor.Normal
        };

        monnaExplanation.choices.Add(choicePrice);
        monnaExplanation.choices.Add(choiceSfumato);

        // Node 5: Ritual Requirements
        DialogueNode ritualRequirements = new DialogueNode
        {
            nodeID = "node_ritual_requirements",
            nodeName = "Ritual Requirements",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "The price is not gold, but clarity. You must seek the Fragments of Purity...",
            nodeType = DialogueNodeType.Question
        };

        DialogueChoice choiceAcceptQuest = new DialogueChoice
        {
            choiceID = "choice_accept_quest",
            choiceText = "Ingredients. Alchemy. We will find them.",
            targetNodeID = "node_quest_assigned",
            choiceColor = ChoiceColor.Positive
        };

        DialogueChoice choiceAskMore = new DialogueChoice
        {
            choiceID = "choice_ask_more",
            choiceText = "I want to ask you more",
            targetNodeID = "node_monna_explanation",
            choiceColor = ChoiceColor.Normal
        };

        ritualRequirements.choices.Add(choiceAcceptQuest);
        ritualRequirements.choices.Add(choiceAskMore);

        // Node 6: Quest Assigned (END)
        DialogueNode questAssigned = new DialogueNode
        {
            nodeID = "node_quest_assigned",
            nodeName = "Quest Assigned",
            speakerName = "System",
            dialogueText = "New Mission: The Fragments of Purity",
            isEndNode = true
        };

        DialogueEvent questEvent = new DialogueEvent
        {
            eventType = DialogueEventType.StartQuest,
            eventKey = "fragments_of_purity"
        };
        questAssigned.events.Add(questEvent);

        // Node 7: Sfumato Explanation (RETURN)
        DialogueNode sfumatoExplanation = new DialogueNode
        {
            nodeID = "node_sfumato_explanation",
            nodeName = "Sfumato Explanation",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "You have observed correctly, Disciple. The smile is the bridge between the inner world and the canvas...",
            nextNodeID = "node_monna_explanation"
        };

        // Add all nodes to the tree
        dialogueTree.nodes.AddRange(new[] {
            startNode, monnaResponse, ladyImpatient, monnaExplanation,
            ritualRequirements, questAssigned, sfumatoExplanation
        });

        // Initialize and validate the dialogue tree
        dialogueTree.Initialize();
        dialogueTree.Validate();

        // Create asset file in Unity Editor
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");

        UnityEditor.AssetDatabase.CreateAsset(dialogueTree, "Assets/DialogueTrees/MonnaLisa_Encounter.asset");
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log("✅ Monna Lisa dialogue created and linked!");
    }
}