// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Dialogues/MusicianRevelationDialogue.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Editor utility for creating post-battle dialogue with the Musician, offering party recruitment choices
/// and progression to the Monna Lisa World scene.
/// </summary>
/// <remarks>
/// This script generates a dialogue tree that occurs after defeating the Musician boss.
/// It provides branching choices that determine whether the Musician joins the party
/// or remains as a guardian, with appropriate scene transitions and quest completion.
/// </remarks>
public class MusicianRevelationDialogue : MonoBehaviour
{
    [Header("Portrait Settings")]
    [SerializeField] private Sprite musicianPortrait;
    [SerializeField] private Sprite ladyPortrait;
    [SerializeField] private Sprite shitoPortrait;

    [Header("Scene Transition Settings")]
    [SerializeField] private string monnaLisaWorldScene = "MonnaLisaWorld";

    [Header("Character Unlock Settings")]
    [SerializeField] private string musicianCharacterSlot = "Musician";

    /// <summary>
    /// Creates the Musician revelation dialogue tree as a ScriptableObject asset.
    /// This dialogue triggers after the player defeats the Musician boss and presents
    /// three branching choices that affect party composition.
    /// </summary>
    /// <remarks>
    /// The generated tree includes:
    /// - A linear introduction sequence establishing the Musician's redemption.
    /// - A main branching node with three distinct choices.
    /// - Secondary branching within one of the main paths.
    /// - Conditional events for character unlocking and scene transitions.
    /// The asset is saved to Assets/DialogueTrees/Musician_Revelation.asset.
    /// </remarks>
    [ContextMenu("Create Musician Revelation Dialogue")]
    public void CreateMusicianRevelationDialogue()
    {
        DialogueTree dialogueTree = ScriptableObject.CreateInstance<DialogueTree>();
        dialogueTree.treeID = "musician_revelation";
        dialogueTree.treeName = "Musician - After Defeat";
        dialogueTree.npcName = "The Musician";

        DialogueNode startNode = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "After Defeat",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "It's over, Musician! Your corruption has been broken!",
            nextNodeID = "node_musician_awake"
        };

        DialogueNode musicianAwake = new DialogueNode
        {
            nodeID = "node_musician_awake",
            nodeName = "Musician Awakens",
            speakerName = "The Musician",
            speakerPortrait = musicianPortrait,
            dialogueText = "The noise... finally the silence no longer tears me apart. The four Towers sing in harmony again. Leonardo... what have I done?",
            nextNodeID = "node_lady_explanation"
        };

        DialogueNode ladyExplanation = new DialogueNode
        {
            nodeID = "node_lady_explanation",
            nodeName = "Lady's Explanation",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "It wasn't your fault, Musician. Rac exploited your sensitivity to harmonies. Your music was too pure for this corrupted world.",
            nextNodeID = "node_musician_regret"
        };

        DialogueNode musicianRegret = new DialogueNode
        {
            nodeID = "node_musician_regret",
            nodeName = "Musician's Regret",
            speakerName = "The Musician",
            speakerPortrait = musicianPortrait,
            dialogueText = "But I endangered everyone... Leonardo is still imprisoned because of me. How can I make amends?",
            nextNodeID = "node_main_choices"
        };

        DialogueNode mainChoices = new DialogueNode
        {
            nodeID = "node_main_choices",
            nodeName = "Main Choices",
            speakerName = "Shito",
            speakerPortrait = shitoPortrait,
            dialogueText = "Your torment is over. Now we need your help to save Leonardo.",
            nodeType = DialogueNodeType.Question
        };

        DialogueChoice choiceAcceptHelp = new DialogueChoice
        {
            choiceID = "choice_accept_help",
            choiceText = "Join us. Your music could be the key to defeating Rac.",
            targetNodeID = "node_accept_help",
            choiceColor = ChoiceColor.Positive
        };

        DialogueChoice choiceAskInfo = new DialogueChoice
        {
            choiceID = "choice_ask_info",
            choiceText = "What do you remember about Rac? Where is Leonardo?",
            targetNodeID = "node_rac_revelation",
            choiceColor = ChoiceColor.Quest
        };

        DialogueChoice choiceRefuseHelp = new DialogueChoice
        {
            choiceID = "choice_refuse_help",
            choiceText = "Stay here and guard the towers. Your weakness cost us too much.",
            targetNodeID = "node_refuse_help",
            choiceColor = ChoiceColor.Negative
        };

        mainChoices.choices.Add(choiceAcceptHelp);
        mainChoices.choices.Add(choiceAskInfo);
        mainChoices.choices.Add(choiceRefuseHelp);

        DialogueNode acceptHelp = new DialogueNode
        {
            nodeID = "node_accept_help",
            nodeName = "Accept Help",
            speakerName = "The Musician",
            speakerPortrait = musicianPortrait,
            dialogueText = "Thank you for your mercy, Shito. My music will once again be a tool of creation, not destruction. I will join you.",
            nextNodeID = "node_join_party"
        };

        DialogueNode racRevelation = new DialogueNode
        {
            nodeID = "node_rac_revelation",
            nodeName = "Rac Revelation",
            speakerName = "The Musician",
            speakerPortrait = musicianPortrait,
            dialogueText = "I remember a shadow singing a broken melody... Rac isn't just destruction. He's searching for something in the rural world, something tied to the very essence of creation.",
            nextNodeID = "node_lady_monnalisa"
        };

        DialogueNode ladyMonnalisa = new DialogueNode
        {
            nodeID = "node_lady_monnalisa",
            nodeName = "Lady Identifies",
            speakerName = "Lady with Ermine",
            speakerPortrait = ladyPortrait,
            dialogueText = "Monna Lisa... her wisdom could help us decipher this enigma. We must reach her in the rural world.",
            nodeType = DialogueNodeType.Question
        };

        DialogueChoice choiceJoinAfterInfo = new DialogueChoice
        {
            choiceID = "choice_join_after_info",
            choiceText = "Come with us. We need your insight about Rac.",
            targetNodeID = "node_join_party",
            choiceColor = ChoiceColor.Positive
        };

        DialogueChoice choiceStayAfterInfo = new DialogueChoice
        {
            choiceID = "choice_stay_after_info",
            choiceText = "Stay and protect the towers. We'll handle this alone.",
            targetNodeID = "node_refuse_help",
            choiceColor = ChoiceColor.Normal
        };

        ladyMonnalisa.choices.Add(choiceJoinAfterInfo);
        ladyMonnalisa.choices.Add(choiceStayAfterInfo);

        DialogueNode refuseHelp = new DialogueNode
        {
            nodeID = "node_refuse_help",
            nodeName = "Refuse Help",
            speakerName = "The Musician",
            speakerPortrait = musicianPortrait,
            dialogueText = "I understand. I failed you all. I will guard the towers and ensure no corruption returns. May your journey be harmonious.",
            isEndNode = true
        };

        DialogueEvent transitionWithoutMusicianEvent = new DialogueEvent
        {
            eventType = DialogueEventType.ChangeScene,
            eventValue = monnaLisaWorldScene
        };

        DialogueEvent completeQuestEvent = new DialogueEvent
        {
            eventType = DialogueEventType.CompleteQuest,
            eventKey = "harmonic_towers"
        };

        refuseHelp.events.Add(transitionWithoutMusicianEvent);
        refuseHelp.events.Add(completeQuestEvent);

        DialogueNode joinParty = new DialogueNode
        {
            nodeID = "node_join_party",
            nodeName = "Join Party",
            speakerName = "The Musician",
            speakerPortrait = musicianPortrait,
            dialogueText = "My music is with you. Together, we will restore harmony to this world and free Leonardo!",
            isEndNode = true
        };

        DialogueEvent joinEvent = new DialogueEvent
        {
            eventType = DialogueEventType.UnlockCharacter,
            eventValue = musicianCharacterSlot
        };

        DialogueEvent transitionWithMusicianEvent = new DialogueEvent
        {
            eventType = DialogueEventType.ChangeScene,
            eventValue = monnaLisaWorldScene
        };

        joinParty.events.Add(joinEvent);
        joinParty.events.Add(transitionWithMusicianEvent);
        joinParty.events.Add(completeQuestEvent);

        dialogueTree.nodes.AddRange(new[] {
            startNode, musicianAwake, ladyExplanation, musicianRegret, mainChoices,
            acceptHelp, racRevelation, ladyMonnalisa, refuseHelp, joinParty
        });

        dialogueTree.Initialize();
        dialogueTree.Validate();

#if UNITY_EDITOR
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");

        UnityEditor.AssetDatabase.CreateAsset(dialogueTree, "Assets/DialogueTrees/Musician_Revelation.asset");
        UnityEditor.AssetDatabase.SaveAssets();
#endif

        Debug.Log("✅ Musician revelation dialogue created and linked!");
        Debug.Log($"   🎭 Aggiunge Musician al party solo se scelto");
        Debug.Log($"   🌍 Teletrasporta sempre a: {monnaLisaWorldScene}");
        Debug.Log($"   🎵 Slot personaggio: {musicianCharacterSlot}");
    }

    /// <summary>
    /// Logs debug information outlining the two main narrative paths and their associated events.
    /// This helps verify the correct event triggering based on player choices.
    /// </summary>
    [ContextMenu("Test Dialogue Paths")]
    public void TestDialoguePaths()
    {
        Debug.Log("=== 🧪 TEST MUSICIAN DIALOGUE PATHS ===");
        Debug.Log("PATH 1: Refuse help (NO Musician in party)");
        Debug.Log("   Eventi:");
        Debug.Log($"   - ChangeScene -> {monnaLisaWorldScene}");
        Debug.Log($"   - CompleteQuest -> harmonic_towers");
        Debug.Log("");
        Debug.Log("PATH 2: Accept help (SÌ Musician in party)");
        Debug.Log("   Eventi:");
        Debug.Log($"   - UnlockCharacter -> {musicianCharacterSlot}");
        Debug.Log($"   - ChangeScene -> {monnaLisaWorldScene}");
        Debug.Log($"   - CompleteQuest -> harmonic_towers");
    }

    /// <summary>
    /// Validates that the target Monna Lisa World scene exists in the project's build settings.
    /// Prevents runtime errors when the dialogue attempts to trigger a scene change.
    /// </summary>
    /// <remarks>
    /// This check is performed only in the Unity Editor.
    /// </remarks>
    [ContextMenu("Verify MonnaLisaWorld Scene")]
    public void VerifyMonnaLisaWorldScene()
    {
        Debug.Log("=== 🌍 VERIFY MonnaLisaWorld SCENE ===");
        Debug.Log($"MonnaLisaWorld Scene: {monnaLisaWorldScene}");

#if UNITY_EDITOR
        bool sceneExists = false;
        foreach (var scene in UnityEditor.EditorBuildSettings.scenes)
        {
            if (scene.path.EndsWith($"/{monnaLisaWorldScene}.unity"))
            {
                sceneExists = true;
                break;
            }
        }

        if (sceneExists)
        {
            Debug.Log($"✅ Scene '{monnaLisaWorldScene}' found in build settings");
        }
        else
        {
            Debug.LogError($"❌ Scene '{monnaLisaWorldScene}' NOT FOUND in build settings!");
            Debug.Log("⚠️ Aggiungi la scena a File > Build Settings");
        }
#endif
    }

    /// <summary>
    /// Outputs the current state of portrait Sprite assignments to the Console.
    /// Highlights any missing assignments that would cause portrait UI elements to be empty.
    /// </summary>
    [ContextMenu("Debug Portrait Assignments")]
    public void DebugPortraitAssignments()
    {
        Debug.Log("=== 🖼️ PORTRAIT ASSIGNMENTS ===");
        Debug.Log($"Musician Portrait: {musicianPortrait?.name ?? "NOT ASSIGNED"}");
        Debug.Log($"Lady Portrait: {ladyPortrait?.name ?? "NOT ASSIGNED"}");
        Debug.Log($"Shito Portrait: {shitoPortrait?.name ?? "NOT ASSIGNED"}");

        if (shitoPortrait == null)
        {
            Debug.LogError("❌ SHITO PORTRAIT NOT ASSIGNED!");
        }
    }

    /// <summary>
    /// Locates the Musician NPC GameObject in the current scene and updates its NPCDialogue component
    /// to use the newly created revelation dialogue tree.
    /// </summary>
    /// <remarks>
    /// This method searches for a GameObject named "Musician" and configures its dialogue settings.
    /// It should be called after creating the dialogue tree asset.
    /// </remarks>
    [ContextMenu("Update NPC with New Dialogue")]
    public void UpdateNPCWithNewDialogue()
    {
        GameObject musicianNPC = GameObject.Find("Musician");
        if (musicianNPC != null)
        {
            NPCDialogue npcDialogue = musicianNPC.GetComponent<NPCDialogue>();
            if (npcDialogue != null)
            {
#if UNITY_EDITOR
                DialogueTree dialogueTree = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueTree>(
                    "Assets/DialogueTrees/Musician_Revelation.asset");

                if (dialogueTree != null)
                {
                    npcDialogue.SetDefaultDialogueTree(dialogueTree);
                    npcDialogue.SetNPCName("The Musician");
                    npcDialogue.SetNPCPortrait(musicianPortrait);
                    npcDialogue.SetHideAfterDialogue(true);
                    npcDialogue.SetCanRepeatDialogue(false);
                    Debug.Log("✅ Musician NPC updated with new dialogue!");
                }
                else
                {
                    Debug.LogError("❌ Dialogue tree not found! Create it first with 'Create Musician Revelation Dialogue'");
                }
#endif
            }
            else
            {
                Debug.LogWarning("⚠️ NPCDialogue component not found on Musician GameObject");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ Musician GameObject not found in scene");
        }
    }
}