// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Dialogues/LadyWithErmineDialogue.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using System.Collections;

/// <summary>
/// Dialogue generator script for the Lady with Ermine (Cecilia Gallerani) NPC encounter.
/// Creates the dialogue tree that introduces the Harmonic Towers quest and unlocks Cecilia
/// as a playable party member upon mission acceptance.
/// </summary>
public class LadyWithErmineDialogue : MonoBehaviour
{
    [Header("Portrait Settings")]
    [SerializeField] private Sprite ladyPortrait;
    [SerializeField] private Sprite shitoPortrait;

    // ===================================
    // MAIN DIALOGUE CREATION
    // ===================================

    /// <summary>
    /// Creates the complete Lady with Ermine emergency dialogue tree.
    /// This ContextMenu method generates a ScriptableObject DialogueTree asset with
    /// all nodes, choices, and events for the harmonic towers quest introduction.
    /// </summary>
    [ContextMenu("Create Lady with Ermine Dialogue")]
    public void CreateLadyWithErmineDialogue()
    {
        DialogueTree dialogueTree = ScriptableObject.CreateInstance<DialogueTree>();
        dialogueTree.treeID = "lady_ermine_encounter";
        dialogueTree.treeName = "Lady with Ermine - Emergency";
        dialogueTree.npcName = "Cecilia Gallerani";

        // ===========================================
        // CRITICAL EVENT: Completes the "talk_to_lady" objective
        // Will be added to EVERY choice that exits the initial node.
        // ===========================================
        DialogueEvent talkObjectiveCompleteEvent = new DialogueEvent
        {
            eventType = DialogueEventType.Custom,
            eventKey = "QuestUpdate",
            eventValue = "harmonic_towers:talk_to_lady:1" // QuestID:ObjectiveID:Progress
        };

        // === MAIN NODE - EMERGENCY ALERT ===
        DialogueNode mainNode = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "Emergency Alert",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "Shito! Thank heavens you're here! Leonardo has been kidnapped! I don't know by whom or how, but the Musician has gone mad and destroyed the Harmonic Towers!",
            nodeType = DialogueNodeType.Question
        };

        // !!! The event is NOT in the main node, but in the choices !!!

        // Main choices
        DialogueChoice choiceDetails = new DialogueChoice
        {
            choiceID = "choice_details",
            choiceText = "Kidnapped? What exactly happened?",
            targetNodeID = "node_kidnap_details",
            choiceColor = ChoiceColor.Quest
        };
        choiceDetails.events.Add(talkObjectiveCompleteEvent); // <-- FIX APPLIED

        DialogueChoice choiceTowers = new DialogueChoice
        {
            choiceID = "choice_towers",
            choiceText = "Harmonic Towers? What are they and why are they important?",
            targetNodeID = "node_towers_explanation",
            choiceColor = ChoiceColor.Normal
        };
        choiceTowers.events.Add(talkObjectiveCompleteEvent); // <-- FIX APPLIED

        DialogueChoice choiceMonsters = new DialogueChoice
        {
            choiceID = "choice_monsters",
            choiceText = "Are there dangers? Monsters?",
            targetNodeID = "node_monsters_warning",
            choiceColor = ChoiceColor.Negative
        };
        choiceMonsters.events.Add(talkObjectiveCompleteEvent); // <-- FIX APPLIED

        DialogueChoice choiceAboutHer = new DialogueChoice
        {
            choiceID = "choice_about_her",
            choiceText = "Who are you exactly?",
            targetNodeID = "node_about_her",
            choiceColor = ChoiceColor.Normal
        };
        choiceAboutHer.events.Add(talkObjectiveCompleteEvent); // <-- FIX APPLIED

        DialogueChoice choiceAcceptMission = new DialogueChoice
        {
            choiceID = "choice_accept_mission",
            choiceText = "Okay, I understand. I'll go fix the towers.",
            targetNodeID = "node_mission_accepted",
            choiceColor = ChoiceColor.Positive
        };
        choiceAcceptMission.events.Add(talkObjectiveCompleteEvent); // <-- FIX APPLIED

        mainNode.choices.Add(choiceDetails);
        mainNode.choices.Add(choiceTowers);
        mainNode.choices.Add(choiceMonsters);
        mainNode.choices.Add(choiceAboutHer);
        mainNode.choices.Add(choiceAcceptMission);

        // === KIDNAP DETAILS NODE ===
        DialogueNode kidnapDetails = new DialogueNode
        {
            nodeID = "node_kidnap_details",
            nodeName = "Kidnap Details",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "It was during the last harmonic alignment. A dark energy enveloped the studio. The Musician started screaming about 'imperfections' and 'dissonance', then attacked Leonardo. The Master was dragged into the central tower before it went silent. Now the Musician guards it, completely mad.",
            nextNodeID = "node_start"
        };

        // === TOWERS EXPLANATION NODE ===
        DialogueNode towersExplanation = new DialogueNode
        {
            nodeID = "node_towers_explanation",
            nodeName = "Towers Explanation",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "The four Harmonic Towers maintain balance in this world. They channel creative energy and prevent reality from fading. With them broken, the world is destabilizing. Colors are fading, perspectives are warping. You must restore them to reach the central tower where Leonardo is held.",
            nextNodeID = "node_start"
        };

        // === MONSTERS WARNING NODE ===
        DialogueNode monstersWarning = new DialogueNode
        {
            nodeID = "node_monsters_warning",
            nodeName = "Monsters Warning",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "Yes, the imbalance has created dangerous creatures. Some will chase you on sight - be ready to fight. Others are sleeping guardians - more powerful but you can avoid them by crouching (C) and moving quietly. Press E to interact with aggressive ones, but be careful!",
            nextNodeID = "node_start"
        };

        // === ABOUT HER NODE ===
        DialogueNode aboutHer = new DialogueNode
        {
            nodeID = "node_about_her",
            nodeName = "About Cecilia",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "I am Cecilia Gallerani. Leonardo painted me holding this ermine - a symbol of purity and dignity. I maintain what little balance remains, but without the towers, even my influence fades. The ermine helps me see through illusions - a useful skill against the Musician's madness.",
            nextNodeID = "node_start"
        };

        // === MISSION ACCEPTED NODE (FINAL) ===
        DialogueNode missionAccepted = new DialogueNode
        {
            nodeID = "node_mission_accepted",
            nodeName = "Mission Accepted",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "Thank you, Shito! I will join you on this journey. Together, we can restore the towers and save Leonardo. Let us begin!",
            isEndNode = true
        };

        // Events that launch the quest (unchanged)
        DialogueEvent startQuestEvent = new DialogueEvent
        {
            eventType = DialogueEventType.StartQuest,
            eventKey = "harmonic_towers",
            eventValue = "active"
        };

        DialogueEvent unlockCeciliaEvent = new DialogueEvent
        {
            eventType = DialogueEventType.UnlockCharacter,
            eventValue = "Lady_with_Ermine"
        };

        missionAccepted.events.Add(startQuestEvent);
        missionAccepted.events.Add(unlockCeciliaEvent);

        // === ADD ALL NODES TO TREE ===
        dialogueTree.nodes.AddRange(new[] {
            mainNode,
            kidnapDetails,
            towersExplanation,
            monstersWarning,
            aboutHer,
            missionAccepted
        });

        // === INITIALIZE AND VALIDATE ===
        dialogueTree.Initialize();
        dialogueTree.Validate();

        // === SAVE ASSET ===
#if UNITY_EDITOR
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
        {
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");
        }

        UnityEditor.AssetDatabase.CreateAsset(dialogueTree, "Assets/DialogueTrees/LadyWithErmine_Emergency.asset");
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log("✅ Lady with Ermine emergency dialogue created successfully!");
#endif
    }

    // ===================================
    // NPC UPDATE HELPER
    // ===================================

    /// <summary>
    /// Updates the Lady with Ermine NPC GameObject with the newly created dialogue tree.
    /// This ContextMenu method configures the NPCDialogue component with proper settings
    /// including portrait, NPC name, and dialogue behavior flags.
    /// </summary>
    [ContextMenu("Update NPC with New Dialogue")]
    public void UpdateNPCWithNewDialogue()
    {
        // Fix CS0618: FindAnyObjectByType is preferred over FindObjectOfType
        GameObject ladyNPC = GameObject.Find("LadyWithErmine");
        if (ladyNPC != null)
        {
            NPCDialogue npcDialogue = ladyNPC.GetComponent<NPCDialogue>();
            if (npcDialogue != null)
            {
#if UNITY_EDITOR
                DialogueTree dialogueTree = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueTree>(
                    "Assets/DialogueTrees/LadyWithErmine_Emergency.asset");

                if (dialogueTree != null)
                {
                    npcDialogue.SetDefaultDialogueTree(dialogueTree);
                    npcDialogue.SetNPCName("Cecilia Gallerani");
                    npcDialogue.SetNPCPortrait(ladyPortrait);

                    npcDialogue.SetHideAfterDialogue(true);
                    npcDialogue.SetCanRepeatDialogue(false);

                    Debug.Log("✅ Lady with Ermine NPC updated with new dialogue!");
                }
                else
                {
                    Debug.LogError("❌ Dialogue tree not found! Create it first with 'Create Lady with Ermine Dialogue'");
                }
#endif
            }
            else
            {
                Debug.LogWarning("⚠️ NPCDialogue component not found on LadyWithErmine GameObject");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ LadyWithErmine GameObject not found in scene");
        }
    }
}