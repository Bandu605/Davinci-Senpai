// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/InventoryUIComponent/InventoryPartyManager.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

/// <summary>
/// Manages party member data, selection, and UI synchronization for the inventory system.
/// Handles character unlocking, statistics display, and integration with the PartyManager.
/// Provides comprehensive debugging and validation for party management operations.
/// </summary>
public class InventoryPartyManager
{
    private VisualElement root;
    private InventoryListViewManager listViewManager;
    private CharacterSlot _selectedCharacterSlot = CharacterSlot.None;

    /// <summary>
    /// Initializes the party manager with UI root and list view manager references.
    /// </summary>
    /// <param name="root">The root VisualElement of the UI document.</param>
    /// <param name="listViewManager">The ListView manager for handling party member displays.</param>
    public InventoryPartyManager(VisualElement root, InventoryListViewManager listViewManager)
    {
        this.root = root;
        this.listViewManager = listViewManager;
    }

    /// <summary>
    /// Loads party member data from PartyManager and updates the UI ListView.
    /// Implements fallback behavior when PartyManager is unavailable.
    /// </summary>
    public void LoadPartyData()
    {
        var partyMembers = new List<CharacterSlot>();

        if (PartyManager.Instance != null)
        {
            foreach (var character in PartyManager.Instance.allCharacters)
            {
                if (character.isUnlocked)
                {
                    partyMembers.Add(character.characterSlot);
                    Debug.Log($"👤 Loaded unlocked character: {character.characterName}");
                }
                else
                {
                    Debug.Log($"🔒 Character not unlocked: {character.characterName}");
                }
            }
            Debug.Log($"✅ Party data loaded: {partyMembers.Count} unlocked members out of {PartyManager.Instance.allCharacters.Count} total");
        }
        else
        {
            Debug.LogWarning("⚠️ PartyManager.Instance not found - using fallback");
            partyMembers = new List<CharacterSlot>
            {
                CharacterSlot.Shito,
                CharacterSlot.Vitruvian_Man
            };
        }

        // FORCE LIST REFRESH
        listViewManager.SetPartyMembers(partyMembers);

        // DEBUG: Verify what's being passed to the ListView
        Debug.Log($"🔍 PartyMembers passed to ListView: {partyMembers.Count}");
        foreach (var member in partyMembers)
        {
            Debug.Log($"   - {member}");
        }

        // Ensure the party list is visible
        listViewManager.ShowPartyList();

        // Force ListView rebuild
        listViewManager.RefreshLists();

        Debug.Log("✅ Party loaded and ListView updated");
    }

    /// <summary>
    /// Handles selection of a party member and updates UI accordingly.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot that was selected.</param>
    public void OnPartyMemberSelected(CharacterSlot characterSlot)
    {
        if (characterSlot == CharacterSlot.None)
        {
            Debug.LogWarning("⚠️ Attempt to select CharacterSlot.None");
            return;
        }

        _selectedCharacterSlot = characterSlot;

        var characterData = PartyManager.Instance?.GetCharacterData(characterSlot);
        if (characterData != null && characterData.isUnlocked)
        {
            Debug.Log($"🎯 Character selected in PartyManager: {characterData.characterName}");

            // FORCE statistics update
            UpdateCharacterStatsDisplay(characterSlot);

            Debug.Log($"📊 Statistics updated for {characterSlot}");
        }
        else
        {
            Debug.LogWarning($"⚠️ Character {characterSlot} not found or not unlocked");
            _selectedCharacterSlot = CharacterSlot.None;
        }
    }

    /// <summary>
    /// Gets the currently selected character slot.
    /// </summary>
    /// <returns>The selected CharacterSlot, or CharacterSlot.None if none selected.</returns>
    public CharacterSlot GetSelectedCharacter()
    {
        return _selectedCharacterSlot;
    }

    /// <summary>
    /// Refreshes party data to reflect newly unlocked characters.
    /// </summary>
    public void RefreshPartyData()
    {
        Debug.Log("🔄 Refreshing party data for newly unlocked characters");
        LoadPartyData();

        if (_selectedCharacterSlot != CharacterSlot.None)
        {
            var characterData = PartyManager.Instance?.GetCharacterData(_selectedCharacterSlot);
            if (characterData == null || !characterData.isUnlocked)
            {
                Debug.Log($"🔒 Character {_selectedCharacterSlot} no longer available - deselecting");
                _selectedCharacterSlot = CharacterSlot.None;
                listViewManager.DeselectAll();
            }
            else
            {
                // UPDATE STATISTICS FOR SELECTED CHARACTER
                UpdateCharacterStatsDisplay(_selectedCharacterSlot);
            }
        }
    }

    /// <summary>
    /// Updates the character statistics display in the UI.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot whose statistics to display.</param>
    public void UpdateCharacterStatsDisplay(CharacterSlot characterSlot)
    {
        if (characterSlot == CharacterSlot.None)
        {
            Debug.LogWarning("⚠️ Attempt to update statistics for CharacterSlot.None");

            // 🔥 CORRECTION: Show empty statistics instead of doing nothing
            UpdateEmptyStats();
            return;
        }

        var partyManager = PartyManager.Instance;
        if (partyManager != null)
        {
            var stats = partyManager.GetCharacterTotalStats(characterSlot);

            stats.DebugStats($"📊 Statistics for {characterSlot}: ");

            // SEARCH ONLY FOR THE 5 SIMPLIFIED STATISTIC LABELS
            var hpLabel = root.Q<Label>("char-hp");
            var agilityLabel = root.Q<Label>("char-agility");
            var strengthLabel = root.Q<Label>("char-strength");
            var magicLabel = root.Q<Label>("char-magic");
            var accuracyLabel = root.Q<Label>("char-accuracy");

            Debug.Log($"🔍 UI elements found for character stats - HP: {hpLabel != null}, AGI: {agilityLabel != null}, STR: {strengthLabel != null}, MAG: {magicLabel != null}, ACC: {accuracyLabel != null}");

            // UPDATE ONLY THE 5 SIMPLIFIED STATISTICS
            if (hpLabel != null) hpLabel.text = stats.hp.ToString();
            if (agilityLabel != null) agilityLabel.text = stats.agility.ToString();
            if (strengthLabel != null) strengthLabel.text = stats.strength.ToString();
            if (magicLabel != null) magicLabel.text = stats.magic.ToString();
            if (accuracyLabel != null) accuracyLabel.text = stats.accuracy.ToString();

            Debug.Log($"📊 Statistics updated for {characterSlot}");
        }
        else
        {
            Debug.LogError("❌ PartyManager.Instance is null!");
            UpdateEmptyStats();
        }
    }

    /// <summary>
    /// 🔥 NEW METHOD: Updates statistics with empty values
    /// </summary>
    private void UpdateEmptyStats()
    {
        var hpLabel = root.Q<Label>("char-hp");
        var agilityLabel = root.Q<Label>("char-agility");
        var strengthLabel = root.Q<Label>("char-strength");
        var magicLabel = root.Q<Label>("char-magic");
        var accuracyLabel = root.Q<Label>("char-accuracy");

        if (hpLabel != null) hpLabel.text = "-";
        if (agilityLabel != null) agilityLabel.text = "-";
        if (strengthLabel != null) strengthLabel.text = "-";
        if (magicLabel != null) magicLabel.text = "-";
        if (accuracyLabel != null) accuracyLabel.text = "-";

        Debug.Log("📊 Statistics set to empty values");
    }

    /// <summary>
    /// Gets a list of all unlocked party members.
    /// </summary>
    /// <returns>List of CharacterSlots representing unlocked party members.</returns>
    public List<CharacterSlot> GetUnlockedPartyMembers()
    {
        var unlockedMembers = new List<CharacterSlot>();

        if (PartyManager.Instance != null)
        {
            foreach (var character in PartyManager.Instance.allCharacters)
            {
                if (character.isUnlocked)
                {
                    unlockedMembers.Add(character.characterSlot);
                }
            }
        }

        return unlockedMembers;
    }

    /// <summary>
    /// Checks if a specific character is unlocked.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to check.</param>
    /// <returns>True if the character is unlocked, false otherwise.</returns>
    public bool IsCharacterUnlocked(CharacterSlot characterSlot)
    {
        var characterData = PartyManager.Instance?.GetCharacterData(characterSlot);
        return characterData?.isUnlocked ?? false;
    }

    /// <summary>
    /// Gets the display name of a character.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to get the name for.</param>
    /// <returns>The character's display name as a string.</returns>
    public string GetCharacterName(CharacterSlot characterSlot)
    {
        var characterData = PartyManager.Instance?.GetCharacterData(characterSlot);
        return characterData?.characterName ?? characterSlot.ToString().Replace("_", " ");
    }

    /// <summary>
    /// Gets the portrait sprite of a character.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to get the portrait for.</param>
    /// <returns>The character's portrait Sprite, or null if not available.</returns>
    public Sprite GetCharacterPortrait(CharacterSlot characterSlot)
    {
        var characterData = PartyManager.Instance?.GetCharacterData(characterSlot);
        return characterData?.portrait;
    }

    /// <summary>
    /// Displays debug information about the current party state (ContextMenu method).
    /// </summary>
    [ContextMenu("Debug Party State")]
    public void DebugPartyState()
    {
        Debug.Log("=== PARTY MANAGER DEBUG ===");
        Debug.Log($"Selected Character: {_selectedCharacterSlot}");

        var unlockedMembers = GetUnlockedPartyMembers();
        Debug.Log($"Unlocked Members: {unlockedMembers.Count}");

        foreach (var member in unlockedMembers)
        {
            Debug.Log($" - {member} (Selected: {member == _selectedCharacterSlot})");
        }

        if (PartyManager.Instance != null)
        {
            Debug.Log("All Characters in PartyManager:");
            foreach (var character in PartyManager.Instance.allCharacters)
            {
                Debug.Log($" - {character.characterName}: Unlocked={character.isUnlocked}, Slot={character.characterSlot}");
            }
        }
    }

    /// <summary>
    /// Clears the current character selection.
    /// </summary>
    public void ClearSelection()
    {
        _selectedCharacterSlot = CharacterSlot.None;
        listViewManager.DeselectAll();
        Debug.Log("🗑️ Character selection cleared");
    }

    /// <summary>
    /// Checks if a character is currently selected.
    /// </summary>
    /// <returns>True if a character is selected, false otherwise.</returns>
    public bool HasSelectedCharacter()
    {
        return _selectedCharacterSlot != CharacterSlot.None;
    }

    /// <summary>
    /// Gets the CharacterData for the currently selected character.
    /// </summary>
    /// <returns>The CharacterData of the selected character, or null if none selected.</returns>
    public CharacterData GetSelectedCharacterData()
    {
        if (_selectedCharacterSlot == CharacterSlot.None)
            return null;

        return PartyManager.Instance?.GetCharacterData(_selectedCharacterSlot);
    }

    /// <summary>
    /// Displays debug information about the Party ListView (ContextMenu method).
    /// </summary>
    public void DebugPartyListView()
    {
        Debug.Log("=== PARTY LISTVIEW DEBUG ===");

        var root = GameObject.FindAnyObjectByType<UIDocument>()?.rootVisualElement;
        if (root == null)
        {
            Debug.LogError("❌ Root UI not found");
            return;
        }

        var partyList = root.Q<ListView>("party-list");
        Debug.Log($"Party List found: {partyList != null}");

        if (partyList != null)
        {
            Debug.Log($"Party List visible: {partyList.style.display == DisplayStyle.Flex}");
            Debug.Log($"Party List items: {partyList.itemsSource?.Count ?? 0}");
            Debug.Log($"Party List height: {partyList.resolvedStyle.height}");

            // Verify if there are child elements
            Debug.Log($"Party List child count: {partyList.childCount}");
        }

        // Also verify the items-list
        var itemsList = root.Q<ListView>("items-list");
        Debug.Log($"Items List found: {itemsList != null}");
        if (itemsList != null)
        {
            Debug.Log($"Items List visible: {itemsList.style.display == DisplayStyle.Flex}");
        }
    }
}