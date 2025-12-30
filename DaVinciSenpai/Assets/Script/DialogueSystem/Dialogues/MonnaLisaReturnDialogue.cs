// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Dialogues/MonnaLisaReturnDialogue.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Dialogue generator for the post-quest interaction with Monna Lisa.
/// Creates a branching dialogue tree where players can choose to either
/// accept Monna Lisa's role as the world's anchor or demand she joins the final battle.
/// The choice determines whether Monna Lisa becomes a playable character.
/// </summary>
public class MonnaLisaReturnDialogue : MonoBehaviour
{
    [Header("Portrait Settings")]
    [SerializeField] private Sprite monnaLisaPortrait;
    [SerializeField] private Sprite ladyPortrait;
    [SerializeField] private Sprite shitoPortrait;

    [Header("Scene Transition Settings")]
    [SerializeField] private string finalWorldScene = "FinalWorld";

    /// <summary>
    /// Creates the complete Monna Lisa return dialogue tree with branching narrative choices.
    /// This ContextMenu method generates a ScriptableObject asset that handles the 
    /// post-Fragments of Purity quest interaction and determines party composition.
    /// </summary>
    [ContextMenu("Create Monna Lisa Return Dialogue")]
    public void CreateMonnaLisaReturnDialogue()
    {
        DialogueTree dialogueTree = ScriptableObject.CreateInstance<DialogueTree>();
        dialogueTree.treeID = "monna_lisa_return";
        dialogueTree.treeName = "Monna Lisa - After Quest";
        dialogueTree.npcName = "Monna Lisa";

        // === START NODE - RETURNING WITH FRAGMENTS ===
        DialogueNode startNode = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "Return with Fragments",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "Monna Lisa, we brought the Fragments of Purity. The blend is complete.",
            nextNodeID = "node_monna_concentration"
        };

        // === MONNA'S CONCENTRATION NODE ===
        DialogueNode monnaConcentration = new DialogueNode
        {
            nodeID = "node_monna_concentration",
            nodeName = "Monna's Concentration",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "The Sfumato is ready. The truth is found not in looking at the canvas, but in looking through it.",
            nextNodeID = "node_vision_tarot"
        };

        // === VISION OF TAROT NODE ===
        DialogueNode visionTarot = new DialogueNode
        {
            nodeID = "node_vision_tarot",
            nodeName = "Vision of Tarot",
            speakerName = "System",
            dialogueText = "[Action: Monna Lisa initiates the Vision of Alchemical Tarot...]",
            nextNodeID = "node_lady_reaction"
        };

        // === LADY'S REACTION NODE ===
        DialogueNode ladyReaction = new DialogueNode
        {
            nodeID = "node_lady_reaction",
            nodeName = "Lady's Reaction",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "The light... it's unbearable! What are you showing us, Gioconda?!",
            nextNodeID = "node_monna_revelation"
        };

        // === MONNA'S REVELATION NODE ===
        DialogueNode monnaRevelation = new DialogueNode
        {
            nodeID = "node_monna_revelation",
            nodeName = "Monna's Revelation",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "The Ordeal of the Master. The battle he could not finish... That is where Rac has chained him.",
            nextNodeID = "node_shito_request"
        };

        // === SHITO'S REQUEST NODE ===
        DialogueNode shitoRequest = new DialogueNode
        {
            nodeID = "node_shito_request",
            nodeName = "Shito's Request",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "We will need you down there Monna Lisa",
            nextNodeID = "node_monna_refusal"
        };

        // === MONNA'S REFUSAL NODE (BRANCHING POINT) ===
        DialogueNode monnaRefusal = new DialogueNode
        {
            nodeID = "node_monna_refusal",
            nodeName = "Monna's Refusal",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "I cannot I'm what make this world stable. If I leave this world it will probably collapse.",
            nodeType = DialogueNodeType.Question
        };

        // === BRANCHING CHOICES ===
        DialogueChoice choiceAcceptDuty = new DialogueChoice
        {
            choiceID = "choice_accept_duty",
            choiceText = "You are the anchor that holds this world together. We need your clarity to stabilize the final act.",
            targetNodeID = "node_accept_remain",
            choiceColor = ChoiceColor.Positive
        };

        DialogueChoice choiceDemandJoin = new DialogueChoice
        {
            choiceID = "choice_demand_join",
            choiceText = "This is the final battle, and you are the ultimate truth. You must join us!",
            targetNodeID = "node_demand_join",
            choiceColor = ChoiceColor.Quest
        };

        monnaRefusal.choices.Add(choiceAcceptDuty);
        monnaRefusal.choices.Add(choiceDemandJoin);

        // === PATH 1: ACCEPT HER REMAIN ===
        DialogueNode acceptRemain = new DialogueNode
        {
            nodeID = "node_accept_remain",
            nodeName = "Accept Her Remain",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "You understand the core of creation, Disciple. I am the balance; I cannot enter the chaos...",
            nextNodeID = "node_cecilia_agreement"
        };

        DialogueNode ceciliaAgreement = new DialogueNode
        {
            nodeID = "node_cecilia_agreement",
            nodeName = "Cecilia Agreement",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "She is right, Shito. Her purpose is to prevent the total erasure. We must be the tip of the brush...",
            nextNodeID = "node_monna_final_step"
        };

        DialogueNode monnaFinalStep = new DialogueNode
        {
            nodeID = "node_monna_final_step",
            nodeName = "Monna Final Step",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "The next step is the last step. The vision has opened the path: look to the rupture.",
            isEndNode = true
        };

        // Events for PATH 1 (Monna Lisa does NOT join)
        DialogueEvent transitionWithoutMonnaEvent = new DialogueEvent
        {
            eventType = DialogueEventType.ChangeScene,
            eventValue = finalWorldScene
        };

        DialogueEvent completeQuestEvent = new DialogueEvent
        {
            eventType = DialogueEventType.CompleteQuest,
            eventKey = "fragments_of_purity"
        };

        monnaFinalStep.events.Add(transitionWithoutMonnaEvent);
        monnaFinalStep.events.Add(completeQuestEvent);

        // === PATH 2: DEMAND SHE JOINS ===
        DialogueNode demandJoin = new DialogueNode
        {
            nodeID = "node_demand_join",
            nodeName = "Demand Join",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "Shito, you ask me to abandon the Proportion itself. To leave the balance is to risk the collapse...",
            nextNodeID = "node_shito_determined"
        };

        DialogueNode shitoDetermined = new DialogueNode
        {
            nodeID = "node_shito_determined",
            nodeName = "Shito Determined",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "Let it fade. If Leonardo is freed, we can rebuild the world with a perfect, finished stroke.",
            nextNodeID = "node_monna_acceptance"
        };

        DialogueNode monnaAcceptance = new DialogueNode
        {
            nodeID = "node_monna_acceptance",
            nodeName = "Monna Acceptance",
            speakerName = "Monna Lisa",
            speakerPortrait = monnaLisaPortrait,
            dialogueText = "Very well, Shito. The risk is great, but your will is the most powerful pigment I have ever seen.",
            isEndNode = true
        };

        // Events for PATH 2 (Monna Lisa DOES join)
        DialogueEvent joinEvent = new DialogueEvent
        {
            eventType = DialogueEventType.UnlockCharacter,
            eventValue = "MonnaLisa"
        };

        DialogueEvent transitionWithMonnaEvent = new DialogueEvent
        {
            eventType = DialogueEventType.ChangeScene,
            eventValue = finalWorldScene
        };

        DialogueEvent completeQuestWithMonnaEvent = new DialogueEvent
        {
            eventType = DialogueEventType.CompleteQuest,
            eventKey = "fragments_of_purity"
        };

        monnaAcceptance.events.Add(joinEvent);
        monnaAcceptance.events.Add(transitionWithMonnaEvent);
        monnaAcceptance.events.Add(completeQuestWithMonnaEvent);

        // === ADD ALL NODES TO TREE ===
        dialogueTree.nodes.AddRange(new[] {
            startNode, monnaConcentration, visionTarot, ladyReaction, monnaRevelation,
            shitoRequest, monnaRefusal, acceptRemain, ceciliaAgreement, monnaFinalStep,
            demandJoin, shitoDetermined, monnaAcceptance
        });

        // === INITIALIZE AND VALIDATE ===
        dialogueTree.Initialize();
        dialogueTree.Validate();

        // === SAVE ASSET ===
#if UNITY_EDITOR
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");

        UnityEditor.AssetDatabase.CreateAsset(dialogueTree, "Assets/DialogueTrees/MonnaLisa_Return.asset");
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log("✅ Monna Lisa return dialogue created and linked!");
        Debug.Log($"   🎭 Adds Monna Lisa to party only if choosing 'Demand Join'");
        Debug.Log($"   🌍 Always teleports to: {finalWorldScene}");
        Debug.Log($"   🖼️  Shito portrait added for his dialogue lines");
#endif
    }

    /// <summary>
    /// Tests and displays information about both dialogue paths in the Unity console.
    /// Shows the different outcomes based on player choice at the branching point.
    /// </summary>
    [ContextMenu("Test Both Dialogue Paths")]
    public void TestBothDialoguePaths()
    {
        Debug.Log("=== 🧪 TEST DIALOGUE PATHS ===");
        Debug.Log("PATH 1: Accept her remain (NO Monna Lisa in party)");
        Debug.Log("   Events:");
        Debug.Log($"   - ChangeScene -> {finalWorldScene}");
        Debug.Log($"   - CompleteQuest -> fragments_of_purity");
        Debug.Log("");
        Debug.Log("PATH 2: Demand she joins (YES Monna Lisa in party)");
        Debug.Log("   Events:");
        Debug.Log($"   - UnlockCharacter -> MonnaLisa");
        Debug.Log($"   - ChangeScene -> {finalWorldScene}");
        Debug.Log($"   - CompleteQuest -> fragments_of_purity");
    }

    /// <summary>
    /// Verifies that the target scene exists in the Unity build settings.
    /// Essential for ensuring the scene transition event will work correctly.
    /// </summary>
    [ContextMenu("Verify Scene Exists")]
    public void VerifySceneExists()
    {
        Debug.Log("=== 🌍 VERIFY SCENE EXISTENCE ===");
        Debug.Log($"Final World Scene: {finalWorldScene}");
        bool sceneExists = false;

#if UNITY_EDITOR
        foreach (var scene in UnityEditor.EditorBuildSettings.scenes)
        {
            if (scene.path.EndsWith($"/{finalWorldScene}.unity"))
            {
                sceneExists = true;
                break;
            }
        }
#endif

        if (sceneExists)
        {
            Debug.Log($"✅ Scene '{finalWorldScene}' found in build settings");
        }
        else
        {
            Debug.LogError($"❌ Scene '{finalWorldScene}' NOT FOUND in build settings!");
            Debug.Log("⚠️ Add the scene to File > Build Settings");
        }
    }

    /// <summary>
    /// Debug method to check portrait assignments in the Unity console.
    /// Verifies that all required portrait sprites are properly assigned.
    /// </summary>
    [ContextMenu("Debug Portrait Assignments")]
    public void DebugPortraitAssignments()
    {
        Debug.Log("=== 🖼️ PORTRAIT ASSIGNMENTS ===");
        Debug.Log($"Monna Lisa Portrait: {monnaLisaPortrait?.name ?? "NOT ASSIGNED"}");
        Debug.Log($"Lady Portrait: {ladyPortrait?.name ?? "NOT ASSIGNED"}");
        Debug.Log($"Shito Portrait: {shitoPortrait?.name ?? "NOT ASSIGNED"}");

        if (shitoPortrait == null)
        {
            Debug.LogError("❌ SHITO PORTRAIT NOT ASSIGNED!");
            Debug.Log("⚠️ Assign a Shito image to see his portrait in dialogues");
        }
    }

    /// <summary>
    /// Tests the character unlock event functionality.
    /// Useful for verifying that the Monna Lisa unlock event works correctly.
    /// </summary>
    [ContextMenu("Test Unlock Event")]
    public void TestUnlockEvent()
    {
        Debug.Log("🧪 Testing Monna Lisa unlock...");

        DialogueEvent unlockEvent = new DialogueEvent
        {
            eventType = DialogueEventType.UnlockCharacter,
            eventValue = "MonnaLisa"
        };

        unlockEvent.Execute();
        Debug.Log("✅ Monna Lisa unlock test completed");
    }
}