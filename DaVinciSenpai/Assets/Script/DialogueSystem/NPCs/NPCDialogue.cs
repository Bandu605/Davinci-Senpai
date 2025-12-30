using UnityEngine;

public class NPCDialogue : BaseInteractable
{
    [Header("Dialogue Configuration")]
    [SerializeField] private DialogueTree defaultDialogueTree;
    [SerializeField] private DialogueTree[] conditionalDialogues;

    [Header("NPC Information")]
    [SerializeField] private string npcName = "NPC";
    [SerializeField] private Sprite npcPortrait;

    [Header("Dialogue Behavior")]
    [SerializeField] private bool canRepeatDialogue = true;
    [SerializeField] private float dialogueCooldown = 1f;

    [Header("NPC Behavior After Dialogue")]
    [SerializeField] private bool hideAfterDialogue = false;
    [SerializeField] private bool disableAfterDialogue = false;

    private DialogueTree currentDialogueTree;
    private float lastDialogueTime = 0f;
    private bool isInDialogue = false;

    public string NPCName => npcName;
    public Sprite NPCPortrait => npcPortrait;
    public bool IsInDialogue => isInDialogue;

    protected override void Start()
    {
        base.Start();
        UpdateInteractionText();
    }

    private void UpdateInteractionText()
    {
        if (string.IsNullOrEmpty(interactionText))
        {
            interactionText = "Talk to " + npcName;
        }
    }

    public override void Interact()
    {
        if (!CanStartDialogue()) return;

        Debug.Log("💬 Starting dialogue with " + npcName);
        currentDialogueTree = GetAppropriateDialogueTree();
        if (currentDialogueTree == null) return;

        StartDialogue();
    }

    private bool CanStartDialogue()
    {
        if (isInDialogue) return false;
        if (Time.time - lastDialogueTime < dialogueCooldown) return false;
        if (DialogueManager.Instance == null || DialogueManager.Instance.IsDialogueActive) return false;

        return true;
    }

    private DialogueTree GetAppropriateDialogueTree()
    {
        if (conditionalDialogues != null)
        {
            foreach (var dialogue in conditionalDialogues)
            {
                if (dialogue != null && dialogue.CanStart())
                {
                    return dialogue;
                }
            }
        }
        return defaultDialogueTree;
    }

    private void StartDialogue()
    {
        isInDialogue = true;
        lastDialogueTime = Time.time;

        DialogueManager.Instance.OnDialogueEnded += OnDialogueEnded;
        DialogueManager.Instance.StartDialogue(currentDialogueTree, this);
    }

    private void OnDialogueEnded(DialogueTree tree)
    {
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded -= OnDialogueEnded;
        }

        isInDialogue = false;
        currentDialogueTree = null;

        // ✅ GESTIONE NPC DOPO DIALOGO
        if (hideAfterDialogue || disableAfterDialogue)
        {
            HandleNPCAfterDialogue();
        }

        if (!canRepeatDialogue)
        {
            HideUI();
            enabled = false;
        }
    }

    private void HandleNPCAfterDialogue()
    {
        if (hideAfterDialogue)
        {
            // Nasconde l'NPC (renderer e collider)
            var renderers = GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                renderer.enabled = false;
            }

            var colliders = GetComponentsInChildren<Collider>();
            foreach (var collider in colliders)
            {
                collider.enabled = false;
            }

            Debug.Log($"🎭 NPC {npcName} hidden after dialogue");
        }

        if (disableAfterDialogue)
        {
            // Disabilita completamente il GameObject
            gameObject.SetActive(false);
            Debug.Log($"🚫 NPC {npcName} disabled after dialogue");
        }
    }

    // Metodo per configurare il comportamento post-dialogo
    public void SetHideAfterDialogue(bool hide)
    {
        hideAfterDialogue = hide;
    }

    public void SetDisableAfterDialogue(bool disable)
    {
        disableAfterDialogue = disable;
    }

    // Aggiungi tutti i metodi mancanti
    public void SetNPCName(string newName)
    {
        npcName = newName;
        UpdateInteractionText();
    }

    public void SetNPCPortrait(Sprite portrait)
    {
        npcPortrait = portrait;
    }

    public void SetDefaultDialogueTree(DialogueTree tree)
    {
        defaultDialogueTree = tree;
    }

    public void SetDialogueTree(DialogueTree newTree)
    {
        if (isInDialogue) return;
        defaultDialogueTree = newTree;
    }

    public void SetCanRepeatDialogue(bool canRepeat)
    {
        canRepeatDialogue = canRepeat;
    }

    public void SetDialogueCooldown(float cooldown)
    {
        dialogueCooldown = cooldown;
    }

    public void SetSceneTransition(string sceneName, bool enableTransition = true)
    {
        // Mantenuto per compatibilità, ma ora il cambio scena è gestito dai DialogueEvent
        Debug.Log($"Scene transition set for {npcName} -> {sceneName}");
    }

    public void AddTransitionNode(DialogueNode node)
    {
        // Mantenuto per compatibilità
        Debug.Log($"Transition node added: {node.nodeID}");
    }

    public void ClearTransitionNodes()
    {
        // Mantenuto per compatibilità
        Debug.Log("Transition nodes cleared");
    }

    // Metodo Debug
    [ContextMenu("Debug NPC State")]
    public void DebugNPCState()
    {
        Debug.Log("=== NPC DEBUG: " + npcName + " ===");
        Debug.Log("Default Dialogue: " + (defaultDialogueTree?.treeName ?? "NONE"));
        Debug.Log("Conditional Dialogues: " + (conditionalDialogues?.Length ?? 0));
        Debug.Log("Is In Dialogue: " + isInDialogue);
        Debug.Log("Can Repeat: " + canRepeatDialogue);
        Debug.Log("Last Dialogue Time: " + lastDialogueTime);
        Debug.Log("Cooldown Remaining: " + Mathf.Max(0, dialogueCooldown - (Time.time - lastDialogueTime)) + "s");
    }
}