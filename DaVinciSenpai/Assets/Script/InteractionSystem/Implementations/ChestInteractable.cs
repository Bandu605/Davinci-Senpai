// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Implementation/ChestInteractable.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections;

/// <summary>
/// Interactive chest system with timed sequencing for animations, audio, visual effects, and loot drops.
/// Integrates with quest systems, inventory management, and provides cooldown-based reopening functionality.
/// Implements precise timing for synchronized chest opening experiences.
/// </summary>
public class ChestInteractable : BaseInteractable
{
    [Header("Chest Configuration")]
    [SerializeField] private bool isLocked = false;
    [SerializeField] private string requiredKeyItem = "";
    [SerializeField] private bool canBeReopened = false;
    [SerializeField] private float reopenCooldown = 30f;

    [Header("Quest Integration")]
    [SerializeField] private string chestID = "";
    [SerializeField] private string associatedQuestID = "";

    [Header("Timing Settings - PERFECT SYNC")]
    [SerializeField] private float audioDelay = 0.1f;
    [SerializeField] private float lootDropDelay = 1.5f;
    [SerializeField] private float effectsDelay = 0.5f;

    [Header("Audio Settings")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip lockedSound;
    [SerializeField] private AudioClip unlockSound;
    [SerializeField] private float audioVolume = 1.0f;

    [Header("Visual Effects")]
    [SerializeField] private GameObject openEffect;
    [SerializeField] private GameObject unlockEffect;

    private ChestAnimationStateController chestAnimator;
    private ChestLootSystem lootSystem;
    private AudioSource audioSource;
    private bool isOpened = false;
    private bool isOpening = false;
    private float lastOpenTime = 0f;

    /// <summary>
    /// Gets the unique identifier for this chest, auto-generated if not specified.
    /// </summary>
    public string ChestID => string.IsNullOrEmpty(chestID) ? $"chest_{gameObject.GetInstanceID()}" : chestID;

    /// <summary>
    /// Gets the associated quest identifier.
    /// </summary>
    public string AssociatedQuestID => associatedQuestID;

    /// <summary>
    /// Gets whether the chest has been opened.
    /// </summary>
    public bool IsOpened => isOpened;

    /// <summary>
    /// Gets whether the chest is currently locked.
    /// </summary>
    public bool IsLocked => isLocked;

    /// <summary>
    /// Gets the required key item name for unlocking.
    /// </summary>
    public string RequiredKeyItem => requiredKeyItem;

    /// <summary>
    /// Initializes chest components including animation controller, loot system, and audio source.
    /// Sets up default values and logs initialization status.
    /// </summary>
    protected override void Start()
    {
        base.Start();
        chestAnimator = GetComponent<ChestAnimationStateController>();
        lootSystem = GetComponent<ChestLootSystem>();
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.volume = audioVolume;
        }

        Debug.Log($"🎯 ChestInteractable initialized: {gameObject.name} (ID: {ChestID}, Quest: {associatedQuestID})");
    }

    /// <summary>
    /// Handles player interaction with the chest, initiating the opening sequence if conditions are met.
    /// </summary>
    public override void Interact()
    {
        Debug.Log($"🎯 Chest interaction attempted: {gameObject.name} (ID: {ChestID})");

        if (!CanInteractWithChest())
        {
            Debug.LogWarning($"⚠️ Cannot interact with chest: {gameObject.name}");
            return;
        }

        StartCoroutine(PerfectOpeningSequence());
    }

    /// <summary>
    /// Executes a precisely timed chest opening sequence with synchronized audio, animation, effects, and loot.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private IEnumerator PerfectOpeningSequence()
    {
        isOpening = true;
        Debug.Log($"🚀 Starting PERFECT chest opening sequence: {gameObject.name}");

        // Notify quest system if associated with a quest
        if (!string.IsNullOrEmpty(associatedQuestID))
        {
            ChestEvents.OnChestOpened?.Invoke(ChestID, associatedQuestID);
            Debug.Log($"📢 Notified quest system: Chest {ChestID} opened for quest {associatedQuestID}");
        }

        // Immediate audio
        PlayOpenSound();

        // Immediate animation
        if (chestAnimator != null)
        {
            chestAnimator.TriggerOpenAnimation();
            Debug.Log("🎬 Chest animation triggered immediately");
        }
        else
        {
            Debug.LogWarning("⚠️ No ChestAnimationStateController found!");
        }

        // Visual effects with controlled delay
        yield return new WaitForSeconds(effectsDelay);
        PlayVisualEffects();

        // Loot with longer delay
        yield return new WaitForSeconds(lootDropDelay - effectsDelay);
        DropLoot();

        isOpened = true;
        lastOpenTime = Time.time;
        HideUI();
        isOpening = false;

        Debug.Log($"🏁 Chest opening sequence COMPLETED: {gameObject.name}");

        // DO NOT unlock audio here - managed by InteractionSystem
    }

    /// <summary>
    /// Determines if the chest can be interacted with based on its current state and player conditions.
    /// </summary>
    /// <returns>True if the chest can be interacted with, false otherwise.</returns>
    private bool CanInteractWithChest()
    {
        if (isOpened && !canBeReopened)
        {
            Debug.Log("📦 Chest already opened and cannot be reopened");
            return false;
        }

        if (isOpening)
        {
            Debug.Log("⏳ Chest is currently opening");
            return false;
        }

        if (isOpened && canBeReopened)
        {
            float timeSinceLastOpen = Time.time - lastOpenTime;
            if (timeSinceLastOpen < reopenCooldown)
            {
                Debug.Log($"⏰ Chest on cooldown: {reopenCooldown - timeSinceLastOpen:F1}s remaining");
                return false;
            }
        }

        if (isLocked)
        {
            bool hasKey = CheckForKeyItem();
            if (!hasKey)
            {
                Debug.Log($"🔒 Chest is locked! Required key: {requiredKeyItem}");
                PlayLockedSound();
                return false;
            }
            else
            {
                Debug.Log($"🔑 Key found: {requiredKeyItem} - unlocking chest");
                PlayUnlockSound();
                UnlockChest();
            }
        }

        return true;
    }

    /// <summary>
    /// Checks if the player has the required key item in their inventory.
    /// </summary>
    /// <returns>True if player has the key item, false otherwise.</returns>
    private bool CheckForKeyItem()
    {
        if (string.IsNullOrEmpty(requiredKeyItem))
            return true;

        if (PlayerInventory.Instance != null)
        {
            bool hasKey = PlayerInventory.Instance.HasItem(requiredKeyItem);
            Debug.Log($"🔍 Key check: {requiredKeyItem} - {hasKey}");
            return hasKey;
        }

        Debug.LogError("❌ PlayerInventory instance not found!");
        return false;
    }

    /// <summary>
    /// Unlocks the chest, consumes the key item if necessary, and triggers unlock events and effects.
    /// </summary>
    private void UnlockChest()
    {
        isLocked = false;

        // Notify quest system of unlock
        if (!string.IsNullOrEmpty(associatedQuestID))
        {
            ChestEvents.OnChestUnlocked?.Invoke(ChestID, associatedQuestID);
            Debug.Log($"📢 Notified quest system: Chest {ChestID} unlocked for quest {associatedQuestID}");
        }

        // Consume key item from inventory
        if (!string.IsNullOrEmpty(requiredKeyItem) && PlayerInventory.Instance != null)
        {
            bool keyRemoved = PlayerInventory.Instance.RemoveItem(requiredKeyItem);
            if (keyRemoved)
            {
                Debug.Log($"🗝️ Key consumed: {requiredKeyItem}");
            }
        }

        // Play unlock visual effect
        if (unlockEffect != null)
        {
            Instantiate(unlockEffect, transform.position, Quaternion.identity);
        }
    }

    /// <summary>
    /// Plays the chest opening sound effect immediately.
    /// </summary>
    private void PlayOpenSound()
    {
        if (openSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(openSound);
            Debug.Log("🔊 Played chest open sound (IMMEDIATE)");
        }
    }

    /// <summary>
    /// Plays the locked chest sound effect.
    /// </summary>
    private void PlayLockedSound()
    {
        if (lockedSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(lockedSound);
            Debug.Log("🔊 Played locked sound");
        }
    }

    /// <summary>
    /// Plays the chest unlocking sound effect.
    /// </summary>
    private void PlayUnlockSound()
    {
        if (unlockSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(unlockSound);
            Debug.Log("🔊 Played unlock sound");
        }
    }

    /// <summary>
    /// Plays visual effects for chest opening after the specified delay.
    /// </summary>
    private void PlayVisualEffects()
    {
        if (openEffect != null)
        {
            Instantiate(openEffect, transform.position, Quaternion.identity);
            Debug.Log("✨ Playing visual effects (during animation)");
        }
    }

    /// <summary>
    /// Triggers the loot drop system after the specified delay.
    /// </summary>
    private void DropLoot()
    {
        if (lootSystem != null)
        {
            Debug.Log($"🎁 Triggering loot drop: {gameObject.name}");
            lootSystem.OnChestOpened();
        }
        else
        {
            Debug.LogWarning("⚠️ No ChestLootSystem found - no loot will be dropped");
        }
    }

    /// <summary>
    /// Tests the perfect opening sequence (ContextMenu method for editor testing).
    /// </summary>
    [ContextMenu("Test Perfect Opening")]
    public void TestPerfectOpening()
    {
        if (!isOpened)
        {
            Debug.Log("🧪 Testing perfect opening sequence");
            StartCoroutine(PerfectOpeningSequence());
        }
        else
        {
            Debug.Log("⚠️ Chest already opened");
        }
    }

    /// <summary>
    /// Displays detailed debug information about the chest's current state (ContextMenu method).
    /// </summary>
    [ContextMenu("Debug Chest State")]
    public void DebugChestState()
    {
        Debug.Log($"=== 🎯 CHEST DEBUG: {gameObject.name} ===");
        Debug.Log($"Chest ID: {ChestID}");
        Debug.Log($"Associated Quest: {associatedQuestID}");
        Debug.Log($"Is Opened: {isOpened}");
        Debug.Log($"Is Opening: {isOpening}");
        Debug.Log($"Is Locked: {isLocked}");
        Debug.Log($"Can Be Reopened: {canBeReopened}");
        Debug.Log($"Required Key: {requiredKeyItem}");
        Debug.Log($"Has ChestAnimator: {chestAnimator != null}");
        Debug.Log($"Has LootSystem: {lootSystem != null}");
        Debug.Log($"Has AudioSource: {audioSource != null}");
    }
}