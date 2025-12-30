// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Dialogues/RacEncounterDialogue.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Dialogue creation utility for Rac encounter sequences with labyrinth mechanics.
/// Demonstrates complex dialogue with character switching, environmental events,
/// and labyrinth quest integration.
/// Features custom events for environmental manipulation and dynamic portrait assignments.
/// </summary>
/// <remarks>
/// This class creates a dialogue tree for a climactic encounter with the antagonist Rac.
/// Includes special events that trigger labyrinth growth and quest progression systems.
/// </remarks>
public class RacEncounterDialogue : MonoBehaviour
{
    [Header("Portrait Settings")]
    [Tooltip("Portrait sprite for Rac character dialogue")]
    [SerializeField] private Sprite racPortrait;

    [Tooltip("Portrait sprite for Shito character dialogue")]
    [SerializeField] private Sprite shitoPortrait;

    [Tooltip("Portrait sprite for Lady with Ermine character dialogue")]
    [SerializeField] private Sprite ladyPortrait;

    [Header("Event Settings")]
    [Tooltip("Quest identifier for labyrinth escape quest progression")]
    [SerializeField] private string labyrinthQuestID = "labyrinth_escape";

    /// <summary>
    /// Creates a complete Rac encounter dialogue tree through Unity Editor ContextMenu.
    /// Constructs a multi-branch narrative with environmental events and quest integration.
    /// </summary>
    /// <remarks>
    /// Creates a dialogue tree featuring:
    /// - Dynamic character portrait switching
    /// - Custom events triggering labyrinth environmental changes
    /// - Multiple branching paths with different emotional tones
    /// - Quest progression integration with completion events
    /// </remarks>
    [ContextMenu("Create Rac Encounter Dialogue")]
    public void CreateRacEncounterDialogue()
    {
        DialogueTree dialogueTree = ScriptableObject.CreateInstance<DialogueTree>();
        dialogueTree.treeID = "rac_encounter";
        dialogueTree.treeName = "Rac - Deception and Escape";
        dialogueTree.npcName = "Rac";

        // ==================== EVENTS ====================

        // Event: Rac slams hand (starts labyrinth growth)
        DialogueEvent racSlamsHandEvent = new DialogueEvent
        {
            eventType = DialogueEventType.Custom,
            eventKey = "RacSlamsHand",
            eventValue = "start_labyrinth_growth"
        };

        // Event: Complete dialogue with Rac (for quest)
        DialogueEvent completeRacDialogueEvent = new DialogueEvent
        {
            eventType = DialogueEventType.Custom,
            eventKey = "QuestUpdate",
            eventValue = $"{labyrinthQuestID}:talk_to_rac:1"
        };

        // Event: Start labyrinth quest
        DialogueEvent startLabyrinthQuestEvent = new DialogueEvent
        {
            eventType = DialogueEventType.StartQuest,
            eventKey = "navigate_living_labyrinth"
        };

        // ==================== INITIAL SEQUENCE ====================

        DialogueNode startNode = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "Rac's Arrival",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "The little Shito finally arrives at the Ordeal. You followed the path I laid out...",
            nextNodeID = "node_shito_response_1"
        };

        // Shito with portrait!
        DialogueNode shitoResponse1 = new DialogueNode
        {
            nodeID = "node_shito_response_1",
            nodeName = "Shito's Challenge",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait, // SHITO IMAGE
            dialogueText = "I am not your puppet, Rac! I've come for Leonardo! Where is he?",
            nextNodeID = "node_rac_reveal"
        };

        DialogueNode racReveal = new DialogueNode
        {
            nodeID = "node_rac_reveal",
            nodeName = "Rac's Reveal",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "The Master is exactly where I put him: at the heart of his greatest failure...",
            nextNodeID = "node_lady_defiance"
        };

        DialogueNode ladyDefiance = new DialogueNode
        {
            nodeID = "node_lady_defiance",
            nodeName = "Lady's Defiance",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "You feed on failure and despair, Rac. You are the shadow of the machine...",
            nextNodeID = "node_rac_taunt"
        };

        DialogueNode racTaunt = new DialogueNode
        {
            nodeID = "node_rac_taunt",
            nodeName = "Rac's Taunt",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "Will is a fragile pigment, Lady. I know your origin, Cecilia Gallerani...",
            nextNodeID = "node_rac_labyrinth"
        };

        // CRITICAL NODE: Rac slams hand on ground
        DialogueNode racLabyrinth = new DialogueNode
        {
            nodeID = "node_rac_labyrinth",
            nodeName = "Rac Creates Labyrinth",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "ENOUGH! Witness the truth of this world!",
            nextNodeID = "node_labyrinth_forming"
        };

        // Add RAC SLAMS HAND event to this node
        racLabyrinth.events.Add(racSlamsHandEvent);

        // Descriptive node (system)
        DialogueNode labyrinthForming = new DialogueNode
        {
            nodeID = "node_labyrinth_forming",
            nodeName = "Labyrinth Forming",
            speakerName = "System",
            dialogueText = "[Rac SLAMS a massive hand down. The ground trembles violently. The ruined landscape shimmers and twists, transforming into a confusing, living labyrinth that begins to RISE from the depths...]",
            nextNodeID = "node_main_choices"
        };

        // ==================== MAIN CHOICES ====================

        DialogueNode mainChoices = new DialogueNode
        {
            nodeID = "node_main_choices",
            nodeName = "Main Choices",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "Welcome to my canvas, little artists. The real battle begins now! The labyrinth grows with every breath you take...",
            nodeType = DialogueNodeType.Question
        };

        DialogueChoice choiceFear = new DialogueChoice
        {
            choiceID = "choice_fear",
            choiceText = "What have you done to the world? It's changing!",
            targetNodeID = "node_fear_response",
            choiceColor = ChoiceColor.Negative
        };

        DialogueChoice choiceMotive = new DialogueChoice
        {
            choiceID = "choice_motive",
            choiceText = "You talk about art and failure. But your goal is just to destroy! What do you want?",
            targetNodeID = "node_motive_response",
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice choiceConfront = new DialogueChoice
        {
            choiceID = "choice_confront",
            choiceText = "I will find my way through this maze and defeat you!",
            targetNodeID = "node_confront_response",
            choiceColor = ChoiceColor.Positive
        };

        mainChoices.choices.Add(choiceFear);
        mainChoices.choices.Add(choiceMotive);
        mainChoices.choices.Add(choiceConfront);

        // ==================== BRANCH 1: FEAR RESPONSE ====================

        DialogueNode fearResponse = new DialogueNode
        {
            nodeID = "node_fear_response",
            nodeName = "Fear Response",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "The truth is always in motion, Disciple. I have not changed the world; I have simply revealed its true nature: Chaos. And Chaos feeds on fear...",
            nextNodeID = "node_lady_guidance_fear"
        };

        DialogueNode ladyGuidanceFear = new DialogueNode
        {
            nodeID = "node_lady_guidance_fear",
            nodeName = "Lady's Guidance (Fear)",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "Look past the ink, Shito! Use your brush to find the Proportion that Rac cannot erase. The labyrinth grows, but so does your understanding!",
            isEndNode = true
        };

        // Add completion events
        ladyGuidanceFear.events.Add(completeRacDialogueEvent);
        ladyGuidanceFear.events.Add(startLabyrinthQuestEvent);

        // ==================== BRANCH 2: MOTIVE RESPONSE ====================

        DialogueNode motiveResponse = new DialogueNode
        {
            nodeID = "node_motive_response",
            nodeName = "Motive Response",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "Destruction is art, boy! It is the necessary stroke! Leonardo sought the universal genius... but genius without destruction is sterile. I am the shadow he needed to become complete!",
            nextNodeID = "node_shito_response_motive"
        };

        DialogueNode shitoResponseMotive = new DialogueNode
        {
            nodeID = "node_shito_response_motive",
            nodeName = "Shito's Retort",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait, // SHITO IMAGE
            dialogueText = "You're not a shadow, you're a parasite! Leonardo's art creates, yours only consumes!",
            nextNodeID = "node_main_choices" // RETURN TO CHOICES
        };

        // ==================== BRANCH 3: CONFRONT RESPONSE ====================

        DialogueNode confrontResponse = new DialogueNode
        {
            nodeID = "node_confront_response",
            nodeName = "Confrontation",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "Bold words for someone lost in my labyrinth! The walls shift, the paths change. Your courage will become despair...",
            nextNodeID = "node_shito_final"
        };

        DialogueNode shitoFinal = new DialogueNode
        {
            nodeID = "node_shito_final",
            nodeName = "Shito's Final Words",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait, // SHITO IMAGE
            dialogueText = "Watch me, Rac. I'll paint my own way through your maze!",
            isEndNode = true
        };

        // Add completion events
        shitoFinal.events.Add(completeRacDialogueEvent);
        shitoFinal.events.Add(startLabyrinthQuestEvent);

        // ==================== ADD ALL NODES ====================

        dialogueTree.nodes.AddRange(new DialogueNode[] {
            startNode,
            shitoResponse1,
            racReveal,
            ladyDefiance,
            racTaunt,
            racLabyrinth,        // Node with RacSlamsHand event
            labyrinthForming,    // Descriptive node
            mainChoices,
            fearResponse,
            ladyGuidanceFear,    // End branch 1
            motiveResponse,
            shitoResponseMotive, // Return to choices
            confrontResponse,
            shitoFinal           // End branch 3
        });

        dialogueTree.Initialize();
        dialogueTree.Validate();

#if UNITY_EDITOR
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
        {
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");
        }

        UnityEditor.AssetDatabase.CreateAsset(dialogueTree, "Assets/DialogueTrees/Rac_Encounter_Dialogue.asset");
        UnityEditor.AssetDatabase.SaveAssets();
#endif

        Debug.Log("✅ Rac encounter dialogue created with:");
        Debug.Log("   🖼️  Shito portrait when Shito speaks");
        Debug.Log("   👊 RacSlamsHand event at node 'rac_labyrinth'");
        Debug.Log("   🎯 Quest completion events on ending nodes");
        Debug.Log("   🔄 Return-to-choices for some paths");
    }

    /// <summary>
    /// Tests dialogue event functionality through Unity Editor ContextMenu.
    /// Simulates key events and logs expected outcomes for verification.
    /// </summary>
    [ContextMenu("Test Dialogue Events")]
    public void TestDialogueEvents()
    {
        Debug.Log("=== 🎭 TESTING RAC DIALOGUE EVENTS ===");

        // Simulate RacSlamsHand event
        DialogueEvent testEvent = new DialogueEvent
        {
            eventType = DialogueEventType.Custom,
            eventKey = "RacSlamsHand",
            eventValue = "start_labyrinth_growth"
        };

        Debug.Log($"🔧 Evento: {testEvent.eventKey} = {testEvent.eventValue}");
        Debug.Log("✅ Questo evento dovrebbe triggerare:");
        Debug.Log("   1. Suono di Rac che sbatte la mano");
        Debug.Log("   2. Inizio crescita labirinto");
        Debug.Log("   3. Inizio musica/effetti labirinto");

        // Simulate QuestUpdate event
        DialogueEvent questEvent = new DialogueEvent
        {
            eventType = DialogueEventType.Custom,
            eventKey = "QuestUpdate",
            eventValue = "labyrinth_escape:talk_to_rac:1"
        };

        Debug.Log($"🎯 Evento Quest: {questEvent.eventKey} = {questEvent.eventValue}");
        Debug.Log("✅ Questo completa l'obiettivo 'Talk to Rac'");
    }

    /// <summary>
    /// Debugs portrait assignments through Unity Editor ContextMenu.
    /// Verifies that all required portrait sprites are properly assigned.
    /// </summary>
    [ContextMenu("Debug Portrait Assignments")]
    public void DebugPortraitAssignments()
    {
        Debug.Log("=== 🖼️ PORTRAIT ASSIGNMENTS ===");
        Debug.Log($"Rac Portrait: {racPortrait?.name ?? "NOT ASSIGNED"}");
        Debug.Log($"Shito Portrait: {shitoPortrait?.name ?? "NOT ASSIGNED"}");
        Debug.Log($"Lady Portrait: {ladyPortrait?.name ?? "NOT ASSIGNED"}");

        if (shitoPortrait == null)
        {
            Debug.LogError("❌ SHITO PORTRAIT NOT ASSIGNED!");
            Debug.Log("⚠️ Assegna un'immagine di Shito per vedere il suo ritratto nei dialoghi");
        }
    }

    /// <summary>
    /// Creates a simplified test dialogue through Unity Editor ContextMenu.
    /// Provides minimal version for rapid testing of core functionality.
    /// </summary>
    [ContextMenu("Create Simple Test Dialogue")]
    public void CreateSimpleTestDialogue()
    {
        // Simplified version for quick testing
        DialogueTree simpleTree = ScriptableObject.CreateInstance<DialogueTree>();
        simpleTree.treeID = "rac_test_simple";
        simpleTree.treeName = "Rac Test (Simple)";
        simpleTree.npcName = "Rac";

        // RacSlamsHand event
        DialogueEvent slamEvent = new DialogueEvent
        {
            eventType = DialogueEventType.Custom,
            eventKey = "RacSlamsHand",
            eventValue = "start_labyrinth_growth"
        };

        // Quest completion event
        DialogueEvent questEvent = new DialogueEvent
        {
            eventType = DialogueEventType.Custom,
            eventKey = "QuestUpdate",
            eventValue = $"{labyrinthQuestID}:talk_to_rac:1"
        };

        DialogueNode node1 = new DialogueNode
        {
            nodeID = "node1",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "So you've come...",
            nextNodeID = "node2"
        };

        DialogueNode node2 = new DialogueNode
        {
            nodeID = "node2",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "Where is Leonardo?",
            nextNodeID = "node3"
        };

        DialogueNode node3 = new DialogueNode
        {
            nodeID = "node3",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "BEHOLD!",
            nextNodeID = "node4"
        };

        // Node with SLAM event
        node3.events.Add(slamEvent);

        DialogueNode node4 = new DialogueNode
        {
            nodeID = "node4",
            speakerName = "System",
            dialogueText = "[Rac SLAMS his hand down! The labyrinth BEGINS TO RISE!]",
            nextNodeID = "node5"
        };

        DialogueNode node5 = new DialogueNode
        {
            nodeID = "node5",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "I will find my way!",
            isEndNode = true
        };

        // Final node with quest event
        node5.events.Add(questEvent);

        simpleTree.nodes.AddRange(new[] { node1, node2, node3, node4, node5 });
        simpleTree.Initialize();

#if UNITY_EDITOR
        UnityEditor.AssetDatabase.CreateAsset(simpleTree, "Assets/DialogueTrees/Rac_Test_Simple.asset");
        UnityEditor.AssetDatabase.SaveAssets();
#endif

        Debug.Log("✅ Simple test dialogue created!");
        Debug.Log("   👊 Event at node3: RacSlamsHand");
        Debug.Log("   🎯 Event at node5: QuestUpdate");
    }
}