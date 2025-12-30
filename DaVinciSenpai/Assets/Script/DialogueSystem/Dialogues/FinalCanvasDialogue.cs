// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Dialogues/FinalCanvasDialogue.cs
// Version: beta 1.2.0 - Dialogue only (battle started by LabyrinthQuest like TutorialQuest)
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Utility editor: genera il DialogueTree "final_canvas".
/// PATCH IMPORTANTE (richiesta Lorenzo):
/// - Questo dialogue NON deve avviare la battle tramite CustomEvent.
/// - La battle finale parte dalla LabyrinthQuest quando il dialogue termina (come TutorialQuest).
/// </summary>
public class FinalCanvasDialogue : MonoBehaviour
{
    [Header("Portrait Settings")]
    [SerializeField] private Sprite racPortrait;
    [SerializeField] private Sprite shitoPortrait;
    [SerializeField] private Sprite ladyPortrait;
    [SerializeField] private Sprite leonardoPortrait;

    [ContextMenu("Create Final Canvas Dialogue")]
    public void CreateFinalCanvasDialogue()
    {
        DialogueTree dialogueTree = ScriptableObject.CreateInstance<DialogueTree>();
        dialogueTree.treeID = "final_canvas";
        dialogueTree.treeName = "Final Canvas - Before Battle";
        dialogueTree.npcName = "Rac";

        // ==================== SEQUENZA INIZIALE ====================

        DialogueNode startNode = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "Rac's Triumph",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "You finished the maze. Predictable. The Disciple always reaches the Master, just as the car reaches its destination.",
            nextNodeID = "node_shito_demand"
        };

        DialogueNode shitoDemand = new DialogueNode
        {
            nodeID = "node_shito_demand",
            nodeName = "Shito's Demand",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "Rac! Let him go!",
            nextNodeID = "node_rac_explanation"
        };

        DialogueNode racExplanation = new DialogueNode
        {
            nodeID = "node_rac_explanation",
            nodeName = "Rac's Explanation",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "Let him go? I'm protecting him from himself! Look closely, Shito. Leonardo is not chained by my power alone. He is chained by his own doubt.",
            nodeType = DialogueNodeType.Question
        };

        // Scelte
        DialogueChoice choiceEmotional = new DialogueChoice
        {
            choiceID = "choice_emotional",
            choiceText = "Leonardo, look at me! We've come for you! Your creations are alive because of your genius!",
            targetNodeID = "node_leonardo_response",
            choiceColor = ChoiceColor.Positive
        };

        DialogueChoice choiceMotive = new DialogueChoice
        {
            choiceID = "choice_motive",
            choiceText = "Your game is over, Rac. Why did you really bring me here? Just to watch me fail?",
            targetNodeID = "node_rac_revelation",
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice choiceConfidence = new DialogueChoice
        {
            choiceID = "choice_confidence",
            choiceText = "I saw your labyrinth. It was full of corrupted lines, not depth. I see through your illusions now.",
            targetNodeID = "node_art_confrontation",
            choiceColor = ChoiceColor.Quest
        };

        racExplanation.choices.Add(choiceEmotional);
        racExplanation.choices.Add(choiceMotive);
        racExplanation.choices.Add(choiceConfidence);

        // ==================== RAMO 1 ====================

        DialogueNode leonardoResponse = new DialogueNode
        {
            nodeID = "node_leonardo_response",
            nodeName = "Leonardo's Response",
            speakerName = "Leonardo",
            speakerPortrait = leonardoPortrait,
            dialogueText = "Shito... I tried to paint the soul of war... but the pigment failed... My design was incomplete...",
            nextNodeID = "node_lady_defense"
        };

        DialogueNode ladyDefense = new DialogueNode
        {
            nodeID = "node_lady_defense",
            nodeName = "Lady's Defense",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "No, Master! Your failure here was a technicality, not a flaw of the soul!",
            nextNodeID = "node_shito_art_rebuttal"
        };

        DialogueNode shitoArtRebuttal = new DialogueNode
        {
            nodeID = "node_shito_art_rebuttal",
            nodeName = "Shito's Art Rebuttal",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "You don't understand the first thing about art! The Sfumato isn't about fading; it's about the connection between things!",
            nextNodeID = "node_rac_dismissal"
        };

        DialogueNode racDismissal = new DialogueNode
        {
            nodeID = "node_rac_dismissal",
            nodeName = "Rac's Dismissal",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "Connections are weaknesses, boy. They are the scaffolding I told you to ignore. And weaknesses are what I erase.",
            isEndNode = true // ✅ fine dialogue
        };

        // ==================== RAMO 2 ====================

        DialogueNode racRevelation = new DialogueNode
        {
            nodeID = "node_rac_revelation",
            nodeName = "Rac's Revelation",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "Why the complexity? Because the Ordeal must be worth the effort! You are Kazuto Shiraishi, the boy who nearly died...",
            nextNodeID = "node_lady_advice"
        };

        DialogueNode ladyAdvice = new DialogueNode
        {
            nodeID = "node_lady_advice",
            nodeName = "Lady's Advice",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "He is testing your will, Shito. He wants your emotional collapse. You must use the Chiaroscuro!",
            nextNodeID = "node_shito_defiance"
        };

        DialogueNode shitoDefiance = new DialogueNode
        {
            nodeID = "node_shito_defiance",
            nodeName = "Shito's Defiance",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "I am not an accident, and I am not Fate. I am Shito, and I choose my own finish!",
            nextNodeID = "node_rac_fury"
        };

        DialogueNode racFury = new DialogueNode
        {
            nodeID = "node_rac_fury",
            nodeName = "Rac's Fury",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "Shadow? I am the only reality left! You will be erased, boy!",
            isEndNode = true // ✅ fine dialogue
        };

        // ==================== RAMO 3 ====================

        DialogueNode artConfrontation = new DialogueNode
        {
            nodeID = "node_art_confrontation",
            nodeName = "Art Confrontation",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "My lines are clear! They are the rules of the drawing that you have broken!",
            nextNodeID = "node_lady_analysis"
        };

        DialogueNode ladyAnalysis = new DialogueNode
        {
            nodeID = "node_lady_analysis",
            nodeName = "Lady's Analysis",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "He is correct, Shito. Your victory was an act of creative chaos. To defeat him, you must restore the absolute balance!",
            nextNodeID = "node_shito_realization"
        };

        DialogueNode shitoRealization = new DialogueNode
        {
            nodeID = "node_shito_realization",
            nodeName = "Shito's Realization",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "Balance... The Uomo Vitruviano! Art is science, Rac! The perfect formula!",
            nextNodeID = "node_rac_final_threat"
        };

        DialogueNode racFinalThreat = new DialogueNode
        {
            nodeID = "node_rac_final_threat",
            nodeName = "Rac's Final Threat",
            speakerName = "Rac",
            speakerPortrait = racPortrait,
            dialogueText = "Enough! You have broken every one of my laws to get here. Now, you will pay the price!",
            isEndNode = true // ✅ fine dialogue
        };

        // ==================== ADD NODES ====================

        dialogueTree.nodes.AddRange(new DialogueNode[]
        {
            startNode,
            shitoDemand,
            racExplanation,

            leonardoResponse,
            ladyDefense,
            shitoArtRebuttal,
            racDismissal,

            racRevelation,
            ladyAdvice,
            shitoDefiance,
            racFury,

            artConfrontation,
            ladyAnalysis,
            shitoRealization,
            racFinalThreat
        });

        dialogueTree.Initialize();
        dialogueTree.Validate();

#if UNITY_EDITOR
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");

        UnityEditor.AssetDatabase.CreateAsset(dialogueTree, "Assets/DialogueTrees/Final_Canvas_Dialogue.asset");
        UnityEditor.AssetDatabase.SaveAssets();
#endif

        Debug.Log("✅ Final canvas dialogue created (NO battle events).");
        Debug.Log("✅ La battle finale viene avviata da LabyrinthQuest all'evento OnDialogueEnded(final_canvas).");
    }
}
