// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Dialogues/ShitoVitruvianDialogue.cs
// Version: betha 1.1.1
// Last Modified By: Lorenzo + ChatGPT (rimosso ChangeScene per nuovo flow TutorialQuest->BattleArena->DarkWorld)
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Dialogue generator for the introductory encounter between Shito and the Vitruvian Man.
/// Creates the initial dialogue tree that introduces the game's story, mechanics, and
/// (NOW) does NOT change scene anymore.
/// 
/// IMPORTANT (PATCH):
/// - Prima: alcuni end-node lanciavano un DialogueEventType.ChangeScene (CombatTutorialScene).
/// - Ora: NON deve più cambiare scena dal dialogo.
///   Il flusso corretto è gestito da TutorialQuest:
///   fine dialogo -> StartBattle (BattleArena additiva) -> a fine battle (WIN) -> DarkWorld.
/// </summary>
public class ShitoVitruvianDialogue : MonoBehaviour
{
    [Header("Portrait Settings")]
    [SerializeField] private Sprite vitruvianManPortrait;

    [Header("Scene Transition Settings (Legacy / Debug Only)")]
    [SerializeField] private string combatTestSceneName = "CombatTutorialScene";

    [Header("NPC Reference")]
    [SerializeField] private NPCDialogue npcDialogue;

    /// <summary>
    /// Creates the complete dialogue tree for Shito's first encounter with the Vitruvian Man.
    /// This ContextMenu method generates a ScriptableObject asset that handles the game's
    /// introductory narrative.
    /// </summary>
    [ContextMenu("Create Shito and Vitruvian Man Dialogue")]
    public void CreateShitoVitruvianDialogue()
    {
        DialogueTree dialogueTree = ScriptableObject.CreateInstance<DialogueTree>();
        dialogueTree.treeID = "shito_vitruvian_intro";
        dialogueTree.treeName = "Shito and the Vitruvian Man";
        dialogueTree.npcName = "Vitruvian Man";

        // === VITRUVIAN MAN UNLOCK EVENT ===
        // Rimane valido (se vuoi che si unisca al party o venga sbloccato)
        DialogueEvent unlockVitruvianEvent = new DialogueEvent
        {
            eventType = DialogueEventType.UnlockCharacter,
            eventValue = "Vitruvian_Man"
        };

        // ==========================================================
        // START NODE - VITRUVIAN MAN INTRODUCTION
        // ==========================================================
        DialogueNode startNode = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "Vitruvian Man Introduction",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "We were waiting for you, Shito. Leonardo has been kidnapped by Rac, a dark entity who knows your name and wants to destroy our reality. You are the hero who can change destiny. But first… you must prove to me that you have the strength and courage to wield the Brush of the World.",
            nodeType = DialogueNodeType.Question
        };

        // === START NODE CHOICES ===
        DialogueChoice choice1 = new DialogueChoice
        {
            choiceID = "choice_humility",
            choiceText = "Hero? I'm just an art student.",
            targetNodeID = "node_humility_response",
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice choice2 = new DialogueChoice
        {
            choiceID = "choice_mechanics",
            choiceText = "What are the rules of this world of ink?",
            targetNodeID = "node_mechanics_response",
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice choice3 = new DialogueChoice
        {
            choiceID = "choice_enemy",
            choiceText = "What does Rac mean? And what did he do to Leonardo?",
            targetNodeID = "node_enemy_response",
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice choice4 = new DialogueChoice
        {
            choiceID = "choice_question_npc",
            choiceText = "Why only me? Can't you, the guardian, free him?",
            targetNodeID = "node_question_npc_response",
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice choice5 = new DialogueChoice
        {
            choiceID = "choice_who_are_you",
            choiceText = "Who are you?",
            targetNodeID = "node_who_are_you_response",
            choiceColor = ChoiceColor.Normal
        };

        startNode.choices.Add(choice1);
        startNode.choices.Add(choice2);
        startNode.choices.Add(choice3);
        startNode.choices.Add(choice4);
        startNode.choices.Add(choice5);

        // ==========================================================
        // HUMILITY RESPONSE NODE (BRANCHING)
        // ==========================================================
        DialogueNode humilityResponse = new DialogueNode
        {
            nodeID = "node_humility_response",
            nodeName = "Response to Humility",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "The hero is not chosen for what he is, but for what he can become. You are Shito and your tools are now weapons. Your hand has the power to paint reality. Do not waste it with false modesty. You saw your brush transform. Do you feel it?",
            nodeType = DialogueNodeType.Question
        };

        DialogueChoice acceptanceChoice = new DialogueChoice
        {
            choiceID = "choice_acceptance",
            choiceText = "Yes, I feel the light. Teach me how to use it.",
            targetNodeID = "node_combat_tutorial",
            choiceColor = ChoiceColor.Positive
        };

        DialogueChoice denialChoice = new DialogueChoice
        {
            choiceID = "choice_denial",
            choiceText = "It's not true. It's just a bad dream.",
            targetNodeID = "node_denial_response",
            choiceColor = ChoiceColor.Negative
        };

        DialogueChoice impatienceChoice = new DialogueChoice
        {
            choiceID = "choice_impatience",
            choiceText = "I don't have time. Where is the exit from this drawing?",
            targetNodeID = "node_impatience_response",
            choiceColor = ChoiceColor.Negative
        };

        humilityResponse.choices.Add(acceptanceChoice);
        humilityResponse.choices.Add(denialChoice);
        humilityResponse.choices.Add(impatienceChoice);

        // ==========================================================
        // DENIAL RESPONSE NODE (END)
        // PATCH: rimosso ChangeScene
        // ==========================================================
        DialogueNode denialResponse = new DialogueNode
        {
            nodeID = "node_denial_response",
            nodeName = "Response to Denial",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "Denial is the first illusion to defeat. Observe: even your shadow is an enemy in this world.",
            isEndNode = true
        };

        denialResponse.events.Add(unlockVitruvianEvent);

        // ==========================================================
        // IMPATIENCE RESPONSE NODE (END)
        // PATCH: rimosso ChangeScene
        // ==========================================================
        DialogueNode impatienceResponse = new DialogueNode
        {
            nodeID = "node_impatience_response",
            nodeName = "Response to Impatience",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "You cannot escape, only wake up. You have been chosen. The only 'exit' is to defeat Rac and save Leonardo.",
            isEndNode = true
        };

        impatienceResponse.events.Add(unlockVitruvianEvent);

        // ==========================================================
        // MECHANICS RESPONSE NODE (END)
        // PATCH: rimosso ChangeScene
        // ==========================================================
        DialogueNode mechanicsResponse = new DialogueNode
        {
            nodeID = "node_mechanics_response",
            nodeName = "Response to Mechanics",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "The supreme rule is empirical observation. Art is science. What you believe is true manifests. What you disintegrate disappears. Your brush is the key to this power. Now, grasp the balance of the Drawing.",
            isEndNode = true
        };

        mechanicsResponse.events.Add(unlockVitruvianEvent);

        // ==========================================================
        // ENEMY RESPONSE NODE (LOOP BACK)
        // ==========================================================
        DialogueNode enemyResponse = new DialogueNode
        {
            nodeID = "node_enemy_response",
            nodeName = "Response about Enemy",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "Rac is the shadow that erases. He is the anti-creation. Leonardo was captured in the world of Darkness. But I will not reveal everything to you. Knowledge must be earned.",
            nextNodeID = "node_start"
        };

        // ==========================================================
        // NPC ROLE RESPONSE NODE (LOOP BACK)
        // ==========================================================
        DialogueNode questionNPCResponse = new DialogueNode
        {
            nodeID = "node_question_npc_response",
            nodeName = "Response about NPC Role",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "I am bound by the 'rules of the drawing'. I can maintain balance, but I cannot alter the central story. You are the external element, the creative chaos that can break the chains.",
            nextNodeID = "node_start"
        };

        // ==========================================================
        // WHO ARE YOU RESPONSE NODE
        // ==========================================================
        DialogueNode whoAreYouResponse = new DialogueNode
        {
            nodeID = "node_who_are_you_response",
            nodeName = "Who Are You Response",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "I am the Perfect Proportion. I was born from the theory of the architect Vitruvius and was brought to life, to drawing, by the hand of Leonardo. I am not a person, but a concept: the balance between geometry and nature, the architecture upon which this world of paper and ink is based.",
            nodeType = DialogueNodeType.Question
        };

        DialogueChoice simpleAck = new DialogueChoice
        {
            choiceID = "choice_simple_ack",
            choiceText = "I see.",
            targetNodeID = "node_start",
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice persistentDoubt = new DialogueChoice
        {
            choiceID = "choice_persistent_doubt",
            choiceText = "So, what is your real name?",
            targetNodeID = "node_persistent_doubt_response",
            choiceColor = ChoiceColor.Normal
        };

        whoAreYouResponse.choices.Add(simpleAck);
        whoAreYouResponse.choices.Add(persistentDoubt);

        // ==========================================================
        // PERSISTENT DOUBT RESPONSE NODE (LOOP)
        // ==========================================================
        DialogueNode persistentDoubtResponse = new DialogueNode
        {
            nodeID = "node_persistent_doubt_response",
            nodeName = "Response to Persistent Doubt",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "My name is my purpose. I am the rule. Now, stop looking at the scaffolding and start painting your own picture.",
            nextNodeID = "node_who_are_you_response"
        };

        // ==========================================================
        // COMBAT TUTORIAL NODE (END)
        // PATCH: rimosso ChangeScene
        // ==========================================================
        DialogueNode combatTutorial = new DialogueNode
        {
            nodeID = "node_combat_tutorial",
            nodeName = "Combat Tutorial Start",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "Very well. The time has come to test yourself. Prepare for combat training! Your brush will become your most powerful weapon.",
            isEndNode = true
        };

        combatTutorial.events.Add(unlockVitruvianEvent);

        // === ADD ALL NODES TO TREE ===
        dialogueTree.nodes.Add(startNode);
        dialogueTree.nodes.Add(humilityResponse);
        dialogueTree.nodes.Add(denialResponse);
        dialogueTree.nodes.Add(impatienceResponse);
        dialogueTree.nodes.Add(mechanicsResponse);
        dialogueTree.nodes.Add(enemyResponse);
        dialogueTree.nodes.Add(questionNPCResponse);
        dialogueTree.nodes.Add(whoAreYouResponse);
        dialogueTree.nodes.Add(persistentDoubtResponse);
        dialogueTree.nodes.Add(combatTutorial);

        // === INITIALIZE AND VALIDATE ===
        dialogueTree.Initialize();
        dialogueTree.Validate();

        // === SAVE ASSET ===
#if UNITY_EDITOR
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
        {
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");
        }

        UnityEditor.AssetDatabase.CreateAsset(dialogueTree, "Assets/DialogueTrees/Shito_Vitruvian_Introduction.asset");
        UnityEditor.AssetDatabase.SaveAssets();

        Debug.Log("✅ Shito and Vitruvian Man dialogue created successfully!");
        Debug.Log("🎯 Vitruvian Man will be unlocked when dialogue ends!");
        Debug.Log("🛑 PATCH: Dialogue NO LONGER changes scene. TutorialQuest handles BattleArena -> DarkWorld.");

        ConfigureNPC(dialogueTree);
#endif
    }

    private void ConfigureNPC(DialogueTree dialogueTree)
    {
        if (npcDialogue == null)
        {
            GameObject vitruvianNPC = GameObject.Find("Vitruvian_Man");
            if (vitruvianNPC == null)
            {
                vitruvianNPC = new GameObject("Vitruvian_Man");
                SetupNPCCollider(vitruvianNPC);
            }
            npcDialogue = vitruvianNPC.GetComponent<NPCDialogue>();
            if (npcDialogue == null)
            {
                npcDialogue = vitruvianNPC.AddComponent<NPCDialogue>();
            }
        }

        npcDialogue.SetNPCName("Vitruvian Man");
        npcDialogue.SetNPCPortrait(vitruvianManPortrait);
        npcDialogue.SetDefaultDialogueTree(dialogueTree);
        Debug.Log("✅ NPC configured with dialogue!");
    }

    private void SetupNPCCollider(GameObject npc)
    {
        SphereCollider collider = npc.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = 4f;
        npc.tag = "Interactable";
        npc.AddComponent<AudioSource>();
        npc.AddComponent<Animator>();
        npc.transform.position = Vector3.zero;
    }

    [ContextMenu("Setup Complete NPC")]
    public void SetupCompleteNPC()
    {
        Debug.Log("🚀 Setting up complete NPC system...");
        if (DialogueManager.Instance == null)
        {
            GameObject managerObj = new GameObject("DialogueManager");
            managerObj.AddComponent<DialogueManager>();
            Debug.Log("✅ DialogueManager created");
        }
        CreateShitoVitruvianDialogue();
        Debug.Log("🎯 NPC setup complete!");
    }

    // -----------------------------------------------------------------------------------------
    // DEBUG / LEGACY: Test Scene Transition (non usato nel flow reale)
    // -----------------------------------------------------------------------------------------
    [ContextMenu("Test Scene Transition")]
    public void TestSceneTransition()
    {
        Debug.Log("🧪 Testing scene transition to: " + combatTestSceneName);
        if (Application.CanStreamedLevelBeLoaded(combatTestSceneName))
        {
            SceneManager.LoadScene(combatTestSceneName);
        }
        else
        {
            Debug.LogError($"❌ Scene '{combatTestSceneName}' not found in build settings!");
        }
    }

    [ContextMenu("Debug NPC Configuration")]
    public void DebugNPCConfiguration()
    {
        if (npcDialogue != null)
        {
            Debug.Log("=== NPC CONFIGURATION DEBUG ===");
            Debug.Log("NPC: " + npcDialogue.NPCName);
            Debug.Log("Portrait: " + (vitruvianManPortrait != null ? vitruvianManPortrait.name : "NULL"));

#if UNITY_EDITOR
            DialogueTree dialogueTree = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueTree>(
                "Assets/DialogueTrees/Shito_Vitruvian_Introduction.asset");
            if (dialogueTree != null)
            {
                Debug.Log("Dialogue Tree: " + dialogueTree.treeName);
                Debug.Log("Nodes: " + dialogueTree.nodes.Count);
                int sceneTransitionNodes = 0;
                int unlockEventNodes = 0;

                foreach (var node in dialogueTree.nodes)
                {
                    foreach (var evt in node.events)
                    {
                        if (evt.eventType == DialogueEventType.ChangeScene)
                        {
                            sceneTransitionNodes++;
                            Debug.Log($"   📢 Node '{node.nodeID}' has ChangeScene event -> {evt.eventValue}");
                        }
                        if (evt.eventType == DialogueEventType.UnlockCharacter)
                        {
                            unlockEventNodes++;
                            Debug.Log($"   🔓 Node '{node.nodeID}' has UnlockCharacter event -> {evt.eventValue}");
                        }
                    }
                }
                Debug.Log("Scene Transition Nodes: " + sceneTransitionNodes + " (should be 0 now)");
                Debug.Log("Unlock Character Nodes: " + unlockEventNodes);
            }
            else
            {
                Debug.LogError("❌ Dialogue Tree asset not found!");
            }
#endif
        }
        else
        {
            Debug.LogError("❌ NPC Dialogue not configured! Run 'Setup Complete NPC' first.");
        }
    }

    [ContextMenu("Verify Combat Scene Exists")]
    public void VerifyCombatSceneExists()
    {
        if (Application.CanStreamedLevelBeLoaded(combatTestSceneName))
        {
            Debug.Log($"✅ Scene '{combatTestSceneName}' exists in build settings");
        }
        else
        {
            Debug.LogError($"❌ Scene '{combatTestSceneName}' NOT FOUND in build settings!");
            Debug.Log("⚠️ Please add the scene to File > Build Settings");
        }
    }

    [ContextMenu("Test Vitruvian Man Unlock")]
    public void TestVitruvianManUnlock()
    {
        Debug.Log("🧪 Testing Vitruvian Man unlock...");

        DialogueEvent unlockEvent = new DialogueEvent
        {
            eventType = DialogueEventType.UnlockCharacter,
            eventValue = "Vitruvian_Man"
        };

        unlockEvent.Execute();

        Debug.Log("✅ Vitruvian Man unlock test completed");
    }
}
