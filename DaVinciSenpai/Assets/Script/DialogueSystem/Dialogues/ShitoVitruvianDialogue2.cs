// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Dialogues/VitruvianManGuideDialogue.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Editor utility for creating the Vitruvian Man's guide dialogue tree, offering narrative choices
/// and scene transition to the Gallery World.
/// </summary>
/// <remarks>
/// This script generates a dialogue tree that guides players to meet the Lady with an Ermine.
/// It provides optional exposition about the world and characters before proceeding to the next area.
/// </remarks>
public class VitruvianManGuideDialogue : MonoBehaviour
{
    [Header("Portrait Settings")]
    [SerializeField] private Sprite vitruvianManPortrait;

    /// <summary>
    /// Creates the Vitruvian Man guide dialogue tree as a ScriptableObject asset.
    /// This dialogue offers players a choice to proceed immediately or learn more
    /// about the world and the Lady with an Ermine.
    /// </summary>
    /// <remarks>
    /// The generated tree includes:
    /// - A main question node with three initial choices.
    /// - An affirmative path that triggers scene transition.
    /// - An exposition loop with additional information nodes.
    /// - Circular navigation allowing players to learn more before proceeding.
    /// The asset is saved to Assets/DialogueTrees/VitruvianMan_Guide.asset.
    /// </remarks>
    [ContextMenu("Create Vitruvian Man Guide Dialogue")]
    public void CreateVitruvianManGuideDialogue()
    {
        DialogueTree dialogueTree = ScriptableObject.CreateInstance<DialogueTree>();
        dialogueTree.treeID = "vitruvian_man_guide";
        dialogueTree.treeName = "Vitruvian Man - Ready to Find Guide";
        dialogueTree.npcName = "Vitruvian Man";

        // === NODO PRINCIPALE ===
        DialogueNode mainNode = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "Ready to Find Guide",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "You're ready now we can go and find the \"Lady with an Ermine\", she's going to be our guide.",
            nodeType = DialogueNodeType.Question
        };

        // Scelte per procedere
        DialogueChoice choiceYes = new DialogueChoice
        {
            choiceID = "choice_yes",
            choiceText = "Yes",
            targetNodeID = "node_yes_response",
            choiceColor = ChoiceColor.Positive
        };

        DialogueChoice choiceOkay = new DialogueChoice
        {
            choiceID = "choice_okay",
            choiceText = "Okay",
            targetNodeID = "node_yes_response", // STESSO TARGET - entrambe portano avanti
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice choiceQuestions = new DialogueChoice
        {
            choiceID = "choice_questions",
            choiceText = "Wait, I have more questions",
            targetNodeID = "node_more_questions",
            choiceColor = ChoiceColor.Normal
        };

        mainNode.choices.Add(choiceYes);
        mainNode.choices.Add(choiceOkay);
        mainNode.choices.Add(choiceQuestions);

        // === RISPOSTA AFFERMATIVA (PROCEDI) ===
        DialogueNode yesResponse = new DialogueNode
        {
            nodeID = "node_yes_response",
            nodeName = "Scene Transition",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "Let's go! The Lady with an Ermine awaits us in the Gallery World. She will be our guide through the corrupted realms.",
            isEndNode = true
        };

        // Evento per transizione di scena
        DialogueEvent sceneEvent = new DialogueEvent
        {
            eventType = DialogueEventType.Custom,
            eventKey = "ChangeScene",
            eventValue = "GalleryScene"
        };
        yesResponse.events.Add(sceneEvent);

        // === RISPOSTA DOMANDE AGGIUNTIVE ===
        DialogueNode moreQuestions = new DialogueNode
        {
            nodeID = "node_more_questions",
            nodeName = "More Questions",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "What else do you wish to know before we embark on this journey?",
            nodeType = DialogueNodeType.Question
        };

        DialogueChoice choiceAboutLady = new DialogueChoice
        {
            choiceID = "choice_about_lady",
            choiceText = "Tell me about the Lady with an Ermine",
            targetNodeID = "node_about_lady",
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice choiceAboutDanger = new DialogueChoice
        {
            choiceID = "choice_about_danger",
            choiceText = "What dangers await us?",
            targetNodeID = "node_about_danger",
            choiceColor = ChoiceColor.Normal
        };

        DialogueChoice choiceReadyNow = new DialogueChoice
        {
            choiceID = "choice_ready_now",
            choiceText = "I'm ready now, let's go",
            targetNodeID = "node_yes_response",
            choiceColor = ChoiceColor.Positive
        };

        moreQuestions.choices.Add(choiceAboutLady);
        moreQuestions.choices.Add(choiceAboutDanger);
        moreQuestions.choices.Add(choiceReadyNow);

        // === INFORMAZIONI SULLA LADY ===
        DialogueNode aboutLady = new DialogueNode
        {
            nodeID = "node_about_lady",
            nodeName = "About Lady with Ermine",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "Cecilia Gallerani - the Lady with an Ermine. She embodies elegance and perception. Her portrait was one of Leonardo's masterpieces from his time in Milan. She can see through illusions and detect falsehoods - a crucial skill against Rac's deceptions.",
            nextNodeID = "node_more_questions" // TORNA AL MENU DOMANDE
        };

        // === INFORMAZIONI SUI PERICOLI ===
        DialogueNode aboutDanger = new DialogueNode
        {
            nodeID = "node_about_danger",
            nodeName = "About Dangers",
            speakerName = "Vitruvian Man",
            speakerPortrait = vitruvianManPortrait,
            dialogueText = "Rac has corrupted the Harmonic Towers that maintain balance in this world. The Musician, once a source of inspiration, now spreads dissonance. We must restore harmony before the entire world fades to nothingness.",
            nextNodeID = "node_more_questions" // TORNA AL MENU DOMANDE
        };

        // Aggiungi tutti i nodi all'albero
        dialogueTree.nodes.Add(mainNode);
        dialogueTree.nodes.Add(yesResponse);
        dialogueTree.nodes.Add(moreQuestions);
        dialogueTree.nodes.Add(aboutLady);
        dialogueTree.nodes.Add(aboutDanger);

        // Inizializza e valida
        dialogueTree.Initialize();
        dialogueTree.Validate();

        // Salva come asset
#if UNITY_EDITOR
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
        {
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");
        }
        UnityEditor.AssetDatabase.CreateAsset(dialogueTree, "Assets/DialogueTrees/VitruvianMan_Guide.asset");
        UnityEditor.AssetDatabase.SaveAssets();
#endif

        Debug.Log("✅ Vitruvian Man guide dialogue created and linked!");
    }

    /// <summary>
    /// Locates the Vitruvian Man NPC GameObject in the scene and updates its NPCDialogue component
    /// with the assigned portrait sprite.
    /// </summary>
    /// <remarks>
    /// This method searches for a GameObject named "Vitruvian_Man" and assigns the portrait
    /// that should be displayed during dialogue interactions.
    /// </remarks>
    [ContextMenu("Update Vitruvian Man NPC with Portrait")]
    public void UpdateVitruvianNPCWithPortrait()
    {
        GameObject vitruvianNPC = GameObject.Find("Vitruvian_Man");
        if (vitruvianNPC != null)
        {
            NPCDialogue npcDialogue = vitruvianNPC.GetComponent<NPCDialogue>();
            if (npcDialogue != null)
            {
                npcDialogue.SetNPCPortrait(vitruvianManPortrait);
                Debug.Log("✅ Portrait assigned to Vitruvian Man NPC!");
            }
            else
            {
                Debug.LogWarning("⚠️ NPCDialogue component not found on Vitruvian_Man");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ Vitruvian_Man GameObject not found in scene");
        }
    }

    /// <summary>
    /// Creates a complete Vitruvian Man NPC GameObject with all necessary components
    /// for interaction in the scene.
    /// </summary>
    /// <remarks>
    /// This method generates a new GameObject with:
    /// - Collider for interaction detection.
    /// - NPCDialogue component for conversation handling.
    /// - AudioSource for potential voice lines.
    /// - Animator for character animations.
    /// The NPC is placed at world origin and tagged as "Interactable".
    /// </remarks>
    [ContextMenu("Create Complete Vitruvian NPC")]
    public void CreateCompleteVitruvianNPC()
    {
        // Crea NPC completo con entrambi i dialoghi
        GameObject vitruvianNPC = new GameObject("Vitruvian_Man_Complete");

        // Componenti fisici
        SphereCollider collider = vitruvianNPC.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = 4f;
        vitruvianNPC.tag = "Interactable";

        // Componente dialogo
        NPCDialogue npcDialogue = vitruvianNPC.AddComponent<NPCDialogue>();
        npcDialogue.SetNPCName("Vitruvian Man");
        npcDialogue.SetNPCPortrait(vitruvianManPortrait);
        npcDialogue.SetInteractionText("Talk to Vitruvian Man");
        npcDialogue.SetCanRepeatDialogue(true);
        npcDialogue.SetDialogueCooldown(2f);

        // Componenti aggiuntivi
        vitruvianNPC.AddComponent<AudioSource>();
        Animator animator = vitruvianNPC.AddComponent<Animator>();

        // Posiziona nella scena
        vitruvianNPC.transform.position = Vector3.zero;

        Debug.Log("✅ Complete Vitruvian Man NPC created!");
        Debug.Log("⚠️ Remember to assign DialogueTree assets in Inspector for both intro and guide dialogues");
    }
}