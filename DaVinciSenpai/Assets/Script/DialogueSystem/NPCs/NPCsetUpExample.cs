// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/NPCs/NPCSetupExample.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Example utility class for programmatically setting up NPC GameObjects with dialogue capabilities.
/// Provides ContextMenu methods for rapid NPC creation and configuration during development.
/// Demonstrates proper component setup for interactive dialogue-enabled NPCs.
/// </summary>
/// <remarks>
/// This class is primarily a development tool for quickly creating test NPCs.
/// In production, NPCs would typically be set up manually or through prefab instantiation.
/// </remarks>
public class NPCSetupExample : MonoBehaviour
{
    /// <summary>
    /// Sets up a complete NPC GameObject through Unity Editor ContextMenu.
    /// Creates a new GameObject with all necessary components for dialogue interaction.
    /// </summary>
    /// <remarks>
    /// Creates an NPC with:
    /// - SphereCollider for interaction range detection
    /// - Interactable tag for interaction system
    /// - NPCDialogue component for dialogue management
    /// - AudioSource for dialogue voice playback
    /// - Animator for character animations
    /// </remarks>
    [ContextMenu("Setup NPC GameObject")]
    public void SetupNPCGameObject()
    {
        // Create new NPC GameObject
        GameObject npc = new GameObject("Leonardo");

        // Add interaction collider
        SphereCollider collider = npc.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = 2f;

        // Set tag for interaction system
        npc.tag = "Interactable";

        // Add NPCDialogue component
        NPCDialogue dialogue = npc.AddComponent<NPCDialogue>();

        // Add audio and animation components
        npc.AddComponent<AudioSource>();
        Animator animator = npc.AddComponent<Animator>();

        Debug.Log("✅ NPC GameObject created! Now assign DialogueTree in Inspector");

        // Position NPC in scene
        npc.transform.position = Vector3.zero;
    }

    /// <summary>
    /// Creates a simple test NPC with basic dialogue through Unity Editor ContextMenu.
    /// Provides minimal setup for quick testing of dialogue systems.
    /// </summary>
    /// <remarks>
    /// Creates a test NPC with:
    /// - Essential interaction components
    /// - Pre-configured simple dialogue tree
    /// - Larger interaction radius for easier testing
    /// </remarks>
    [ContextMenu("Create Simple Test NPC")]
    public void CreateSimpleTestNPC()
    {
        // Create test NPC GameObject
        GameObject npc = new GameObject("TestNPC");

        // Essential components
        SphereCollider collider = npc.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = 3f;

        npc.tag = "Interactable";
        NPCDialogue dialogue = npc.AddComponent<NPCDialogue>();
        npc.AddComponent<AudioSource>();

        // Create simple test dialogue for NPC
        CreateTestDialogueForNPC(dialogue);

        Debug.Log("✅ Test NPC created with simple dialogue!");
    }

    /// <summary>
    /// Creates a simple test dialogue tree and assigns it to an NPCDialogue component.
    /// Generates minimal dialogue content for testing basic functionality.
    /// </summary>
    /// <param name="npcDialogue">NPCDialogue component to receive the test dialogue tree.</param>
    /// <remarks>
    /// Creates a single-node dialogue tree with greeting text.
    /// Saves the dialogue tree as an asset in the DialogueTrees folder.
    /// </remarks>
    private void CreateTestDialogueForNPC(NPCDialogue npcDialogue)
    {
        // Create test dialogue tree
        DialogueTree testTree = ScriptableObject.CreateInstance<DialogueTree>();
        testTree.treeID = "test_npc_dialogue";
        testTree.treeName = "Test NPC Dialogue";
        testTree.npcName = "Test NPC";

        // Simple dialogue node
        DialogueNode testNode = new DialogueNode
        {
            nodeID = "node_start",
            nodeName = "Test Greeting",
            speakerName = "Test NPC",
            dialogueText = "Ciao! Questo è un dialogo di test. Funziona tutto!",
            isEndNode = true
        };

        // Add node and initialize tree
        testTree.nodes.Add(testNode);
        testTree.Initialize();

        // Assign dialogue tree to NPC
        npcDialogue.SetDialogueTree(testTree);

#if UNITY_EDITOR
        // Save asset to file system
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/DialogueTrees"))
        {
            UnityEditor.AssetDatabase.CreateFolder("Assets", "DialogueTrees");
        }
        UnityEditor.AssetDatabase.CreateAsset(testTree, "Assets/DialogueTrees/Test_NPC_Dialogue.asset");
        UnityEditor.AssetDatabase.SaveAssets();
#endif
    }
}