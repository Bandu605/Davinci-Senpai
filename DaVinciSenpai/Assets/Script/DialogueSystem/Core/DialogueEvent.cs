// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Core/DialogueEvent.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Serializable data structure representing an executable event triggered by dialogue progression.
/// Defines in-game actions that occur when specific dialogue nodes are reached.
/// Supports multiple event types affecting various game systems (inventory, quests, characters, etc.).
/// </summary>
[System.Serializable]
public class DialogueEvent
{
    /// <summary>
    /// Type of event to execute when triggered.
    /// Determines which game system to interact with and what action to perform.
    /// </summary>
    public DialogueEventType eventType;

    /// <summary>
    /// Primary identifier key for the event (e.g., item ID, quest ID, animation name).
    /// Meaning varies based on eventType.
    /// </summary>
    public string eventKey;

    /// <summary>
    /// Secondary value parameter for the event (e.g., quantity, boolean value, scene name).
    /// Format and meaning depend on eventType.
    /// </summary>
    public string eventValue;

    /// <summary>
    /// Executes the dialogue event based on its configured type and parameters.
    /// Routes execution to appropriate handler method and logs execution details.
    /// </summary>
    /// <remarks>
    /// Each event type triggers specific game system interactions.
    /// Provides detailed logging for debugging event execution flow.
    /// Unhandled event types generate warnings but don't break execution.
    /// </remarks>
    public void Execute()
    {
        Debug.Log($"🎯 Executing DialogueEvent: {eventType} (Key: {eventKey}, Value: {eventValue})");

        switch (eventType)
        {
            case DialogueEventType.SetFlag:
                DialogueManager.Instance.SetFlag(eventKey, bool.Parse(eventValue));
                Debug.Log($"🚩 Flag set: {eventKey} = {eventValue}");
                break;

            case DialogueEventType.GiveItem:
                GiveItem(int.Parse(eventKey), int.Parse(eventValue));
                break;

            case DialogueEventType.RemoveItem:
                RemoveItem(int.Parse(eventKey), int.Parse(eventValue));
                break;

            case DialogueEventType.StartQuest:
                StartQuest(eventKey);
                break;

            case DialogueEventType.CompleteQuest:
                CompleteQuest(eventKey);
                break;

            case DialogueEventType.UnlockCharacter:
                UnlockCharacter(eventValue);
                break;

            case DialogueEventType.PlayAnimation:
                PlayAnimation(eventKey);
                break;

            case DialogueEventType.PlaySound:
                PlaySound(eventKey);
                break;

            case DialogueEventType.GiveMoney:
                GiveMoney(int.Parse(eventValue));
                break;

            case DialogueEventType.ChangeScene:
                ChangeScene(eventValue);
                break;

            case DialogueEventType.Custom:
                DialogueManager.Instance.TriggerCustomEvent(eventKey, eventValue);
                break;

            default:
                Debug.LogWarning($"⚠️ Unhandled event type: {eventType}");
                break;
        }
    }

    /// <summary>
    /// Adds items to player inventory based on event parameters.
    /// </summary>
    /// <param name="itemID">Unique identifier of the item to give.</param>
    /// <param name="quantity">Number of items to add to inventory.</param>
    /// <remarks>
    /// Creates temporary InventoryItem objects - in production should reference ItemDatabase.
    /// Requires PlayerInventory singleton instance to be available.
    /// </remarks>
    private void GiveItem(int itemID, int quantity)
    {
        Debug.Log($"🎁 Giving item: {itemID} x{quantity}");

        if (PlayerInventory.Instance != null)
        {
            // Create base item - consider using ItemDatabase for proper item definitions
            var item = new InventoryItem(
                $"Item_{itemID}",
                itemID,
                null,
                "Item from dialogue event"
            );

            for (int i = 0; i < quantity; i++)
            {
                PlayerInventory.Instance.AddItem(item);
            }

            Debug.Log($"✅ Item given: {itemID} x{quantity}");
        }
        else
        {
            Debug.LogWarning("⚠️ PlayerInventory.Instance is null - cannot give item");
        }
    }

    /// <summary>
    /// Removes items from player inventory based on event parameters.
    /// </summary>
    /// <param name="itemID">Unique identifier of the item to remove.</param>
    /// <param name="quantity">Number of items to remove from inventory.</param>
    /// <remarks>
    /// Currently logs operation - requires proper inventory removal implementation.
    /// Requires PlayerInventory singleton instance to be available.
    /// </remarks>
    private void RemoveItem(int itemID, int quantity)
    {
        Debug.Log($"🗑️ Removing item: {itemID} x{quantity}");

        if (PlayerInventory.Instance != null)
        {
            // Implement item removal logic
            Debug.Log($"✅ Item removed: {itemID} x{quantity}");
        }
        else
        {
            Debug.LogWarning("⚠️ PlayerInventory.Instance is null - cannot remove item");
        }
    }

    /// <summary>
    /// Initiates a quest through the QuestManager system.
    /// </summary>
    /// <param name="questID">Unique identifier of the quest to start.</param>
    /// <remarks>
    /// Requires QuestManager singleton instance to be available.
    /// Provides feedback on whether quest started successfully.
    /// </remarks>
    private void StartQuest(string questID)
    {
        Debug.Log($"📋 Starting quest: {questID}");

        if (QuestManager.Instance != null)
        {
            bool started = QuestManager.Instance.StartQuest(questID);
            if (started)
            {
                Debug.Log($"✅ Quest started successfully: {questID}");
            }
            else
            {
                Debug.LogWarning($"⚠️ Failed to start quest: {questID}");
            }
        }
        else
        {
            Debug.LogError("❌ QuestManager.Instance is null - cannot start quest");
        }
    }

    /// <summary>
    /// Completes a quest through the QuestManager system.
    /// </summary>
    /// <param name="questID">Unique identifier of the quest to complete.</param>
    /// <remarks>
    /// Requires QuestManager singleton instance to be available.
    /// Typically triggers quest completion rewards and progression updates.
    /// </remarks>
    private void CompleteQuest(string questID)
    {
        Debug.Log($"🎉 Completing quest: {questID}");

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.CompleteQuest(questID);
            Debug.Log($"✅ Quest completed: {questID}");
        }
        else
        {
            Debug.LogError("❌ QuestManager.Instance is null - cannot complete quest");
        }
    }

    /// <summary>
    /// Unlocks a character for player use through CharacterUnlockSystem or PartyManager.
    /// </summary>
    /// <param name="characterSlotString">String representation of CharacterSlot enum value.</param>
    /// <remarks>
    /// Attempts to parse string to CharacterSlot enum first.
    /// Prefers CharacterUnlockSystem, falls back to PartyManager direct unlock.
    /// Provides detailed error logging for parsing failures.
    /// </remarks>
    private void UnlockCharacter(string characterSlotString)
    {
        Debug.Log($"🔓 Attempting to unlock character: {characterSlotString}");

        // Try to convert string to CharacterSlot enum
        if (System.Enum.TryParse<CharacterSlot>(characterSlotString, out CharacterSlot slot))
        {
            Debug.Log($"✅ Parsed CharacterSlot: {slot}");

            // Use CharacterUnlockSystem if available
            if (CharacterUnlockSystem.Instance != null)
            {
                CharacterUnlockSystem.Instance.UnlockCharacterThroughStory(slot);
                Debug.Log($"🎉 Character unlocked through CharacterUnlockSystem: {slot}");
            }
            // Fallback to PartyManager
            else if (PartyManager.Instance != null)
            {
                PartyManager.Instance.UnlockCharacter(slot);
                Debug.Log($"🎉 Character unlocked through PartyManager: {slot}");
            }
            else
            {
                Debug.LogError("❌ Neither CharacterUnlockSystem nor PartyManager found!");
            }
        }
        else
        {
            Debug.LogError($"❌ Failed to parse CharacterSlot from string: {characterSlotString}");
            Debug.LogError($"   Available values: {string.Join(", ", System.Enum.GetNames(typeof(CharacterSlot)))}");
        }
    }

    /// <summary>
    /// Triggers an animation on relevant game objects.
    /// </summary>
    /// <param name="animationName">Name of the animation clip or trigger to play.</param>
    /// <remarks>
    /// Currently logs operation - requires integration with AnimationSystem.
    /// Should target appropriate character or object animators.
    /// </remarks>
    private void PlayAnimation(string animationName)
    {
        Debug.Log($"🎭 Playing animation: {animationName}");
        // Implement animation logic
    }

    /// <summary>
    /// Plays a sound effect or music track.
    /// </summary>
    /// <param name="soundName">Name or identifier of the sound to play.</param>
    /// <remarks>
    /// Currently logs operation - requires integration with AudioSystem.
    /// Should reference AudioManager or similar sound system.
    /// </remarks>
    private void PlaySound(string soundName)
    {
        Debug.Log($"🔊 Playing sound: {soundName}");
        // Implement audio logic
    }

    /// <summary>
    /// Adds currency to player's money system.
    /// </summary>
    /// <param name="amount">Quantity of money to add.</param>
    /// <remarks>
    /// Currently logs operation - requires integration with EconomySystem.
    /// Should update player's currency balance appropriately.
    /// </remarks>
    private void GiveMoney(int amount)
    {
        Debug.Log($"💰 Giving money: {amount}");
        // Implement money logic
    }

    /// <summary>
    /// Initiates scene transition with loading screen support.
    /// </summary>
    /// <param name="sceneName">Name of the target scene to load.</param>
    /// <remarks>
    /// Uses DialogueManager for proper scene change preparation if available.
    /// Falls back to LoadingScreenUI for smooth transitions.
    /// Final fallback uses direct SceneManager load if no loading systems available.
    /// </remarks>
    private void ChangeScene(string sceneName)
    {
        Debug.Log($"🔄 ChangeScene event triggered for: {sceneName}");

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.PrepareSceneChange(sceneName);
            Debug.Log($"✅ Scene change prepared: {sceneName}");
        }
        else
        {
            Debug.LogWarning("⚠️ DialogueManager.Instance is null - using loading screen directly");
            // Use loading screen instead of direct loading
            if (LoadingScreenUI.Instance != null)
            {
                LoadingScreenUI.Instance.LoadSceneWithLoading(sceneName);
            }
            else
            {
                Debug.LogError("❌ LoadingScreenUI.Instance not found - falling back to direct load");
                SceneManager.LoadScene(sceneName);
            }
        }
    }
}

/// <summary>
/// Enumeration defining all supported dialogue event types.
/// Determines which game system to interact with when dialogue events trigger.
/// </summary>
public enum DialogueEventType
{
    /// <summary>
    /// Sets boolean flags in DialogueManager for conditional dialogue tracking.
    /// eventKey = flag name, eventValue = "true"/"false".
    /// </summary>
    SetFlag,

    /// <summary>
    /// Adds items to player inventory.
    /// eventKey = item ID, eventValue = quantity.
    /// </summary>
    GiveItem,

    /// <summary>
    /// Removes items from player inventory.
    /// eventKey = item ID, eventValue = quantity.
    /// </summary>
    RemoveItem,

    /// <summary>
    /// Starts a new quest.
    /// eventKey = quest ID, eventValue not used.
    /// </summary>
    StartQuest,

    /// <summary>
    /// Completes an existing quest.
    /// eventKey = quest ID, eventValue not used.
    /// </summary>
    CompleteQuest,

    /// <summary>
    /// Unlocks a character for player use.
    /// eventKey not used, eventValue = CharacterSlot enum string.
    /// </summary>
    UnlockCharacter,

    /// <summary>
    /// Plays an animation on relevant objects.
    /// eventKey = animation name/trigger, eventValue not used.
    /// </summary>
    PlayAnimation,

    /// <summary>
    /// Plays a sound effect or music.
    /// eventKey = sound identifier, eventValue not used.
    /// </summary>
    PlaySound,

    /// <summary>
    /// Adds currency to player.
    /// eventKey not used, eventValue = amount.
    /// </summary>
    GiveMoney,

    /// <summary>
    /// Transitions to a different scene.
    /// eventKey not used, eventValue = scene name.
    /// </summary>
    ChangeScene,

    /// <summary>
    /// Custom event handled by DialogueManager callbacks.
    /// eventKey = custom event identifier, eventValue = custom data.
    /// </summary>
    Custom
}

/// <summary>
/// Enumeration defining quest progression event types.
/// Used by QuestSystem to categorize quest-related state changes.
/// </summary>
public enum QuestEventType
{
    /// <summary>
    /// No specific quest event.
    /// </summary>
    None,

    /// <summary>
    /// Quest initiation event.
    /// </summary>
    Start,

    /// <summary>
    /// Quest progression/milestone event.
    /// </summary>
    Progress,

    /// <summary>
    /// Quest completion event.
    /// </summary>
    Complete
}