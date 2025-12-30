// -----------------------------------------------------------------------------------------
// File: Script/Inventory/System/PartySystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Manages party composition, character selection, and character data for the Renaissance adventure game.
/// Handles party size configuration, character swapping, and portrait loading from Resources.
/// Implements singleton pattern with event-driven notifications for UI updates.
/// </summary>
public class PartySystem : MonoBehaviour
{
    /// <summary>
    /// Gets the singleton instance of the PartySystem.
    /// </summary>
    public static PartySystem Instance { get; private set; }

    [Header("Party Configuration")]
    [SerializeField] private PartySize currentPartySize = PartySize.Four;
    [SerializeField] private List<CharacterSlot> activePartyMembers = new List<CharacterSlot>();

    [Header("Available Characters")]
    [SerializeField]
    private List<CharacterSlot> allCharacters = new List<CharacterSlot>()
    {
        CharacterSlot.Shito,
        CharacterSlot.Vitruvian_Man,
        CharacterSlot.Lady_with_Ermine,
        CharacterSlot.Musician,
        CharacterSlot.Monna_Lisa
    };

    /// <summary>
    /// Event triggered when the party size is changed.
    /// </summary>
    public System.Action<PartySize> OnPartySizeChanged;

    /// <summary>
    /// Event triggered when the party composition (members) changes.
    /// </summary>
    public System.Action<List<CharacterSlot>> OnPartyCompositionChanged;

    /// <summary>
    /// Initializes the singleton instance and sets up the initial party composition.
    /// Implements persistent singleton pattern across scene loads.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeParty();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Initializes the active party based on current party size and available characters.
    /// Populates the party with default characters up to the party size limit.
    /// </summary>
    private void InitializeParty()
    {
        activePartyMembers.Clear();
        int partySize = (int)currentPartySize;
        for (int i = 0; i < Mathf.Min(partySize, allCharacters.Count); i++)
        {
            activePartyMembers.Add(allCharacters[i]);
        }
        OnPartyCompositionChanged?.Invoke(activePartyMembers);
    }

    /// <summary>
    /// Changes the maximum size of the party and reinitializes the composition.
    /// </summary>
    /// <param name="newSize">The new party size setting.</param>
    public void SetPartySize(PartySize newSize)
    {
        if (currentPartySize == newSize) return;
        currentPartySize = newSize;
        InitializeParty();
        OnPartySizeChanged?.Invoke(newSize);
    }

    /// <summary>
    /// Gets the current numerical party size.
    /// </summary>
    /// <returns>The number of active party members allowed.</returns>
    public int GetPartySize() => (int)currentPartySize;

    /// <summary>
    /// Gets a copy of the currently active party members list.
    /// </summary>
    /// <returns>List of CharacterSlots representing active party members.</returns>
    public List<CharacterSlot> GetActivePartyMembers() => new List<CharacterSlot>(activePartyMembers);

    /// <summary>
    /// Gets CharacterData objects for all active party members.
    /// </summary>
    /// <returns>List of CharacterData for active party members.</returns>
    public List<CharacterData> GetActivePartyCharacterData()
    {
        return activePartyMembers.Select(GetCharacterData).ToList();
    }

    /// <summary>
    /// Creates CharacterData for a specific character slot, including portrait loading from Resources.
    /// </summary>
    /// <param name="slot">The CharacterSlot to get data for.</param>
    /// <returns>CharacterData with loaded portrait and default stats, or null for invalid slots.</returns>
    public CharacterData GetCharacterData(CharacterSlot slot)
    {
        if (slot == CharacterSlot.None) return null;

        string charName = GetCharacterDisplayName(slot);

        // --- DEFINITIVE FIX: Load portrait from Resources ---
        Sprite portraitSprite = Resources.Load<Sprite>($"Portraits/{charName}");
        if (portraitSprite == null)
        {
            // Try replacing spaces with underscores if first attempt fails
            portraitSprite = Resources.Load<Sprite>($"Portraits/{charName.Replace(" ", "_")}");
        }

        if (portraitSprite == null)
        {
            Debug.LogWarning($"[PartySystem] Could not find portrait for '{charName}' in Resources/Portraits/");
        }
        // ---------------------------------------------------

        CharacterData data = new CharacterData
        {
            characterSlot = slot,
            characterName = charName,
            level = 1,
            portrait = portraitSprite, // Assign the loaded sprite
            baseStats = new CharacterStats(100, 10, 10, 10, 10),
            isUnlocked = allCharacters.Contains(slot)
        };
        return data;
    }

    /// <summary>
    /// Checks if a specific character is currently in the active party.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to check.</param>
    /// <returns>True if the character is in the party, false otherwise.</returns>
    public bool IsCharacterInParty(CharacterSlot characterSlot) => activePartyMembers.Contains(characterSlot);

    /// <summary>
    /// Swaps an active party member with an available character.
    /// </summary>
    /// <param name="currentMember">The character slot to remove from the party.</param>
    /// <param name="newMember">The character slot to add to the party.</param>
    /// <returns>True if the swap was successful, false otherwise.</returns>
    public bool SwapPartyMember(CharacterSlot currentMember, CharacterSlot newMember)
    {
        if (!activePartyMembers.Contains(currentMember)) return false;
        if (activePartyMembers.Contains(newMember)) return false;

        int index = activePartyMembers.IndexOf(currentMember);
        activePartyMembers[index] = newMember;
        OnPartyCompositionChanged?.Invoke(activePartyMembers);
        return true;
    }

    /// <summary>
    /// Gets a list of characters not currently in the active party.
    /// </summary>
    /// <returns>List of available CharacterSlots that can be added to the party.</returns>
    public List<CharacterSlot> GetAvailableCharacters()
    {
        return allCharacters.Where(c => !activePartyMembers.Contains(c)).ToList();
    }

    /// <summary>
    /// Gets the display name for a character slot.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to get the name for.</param>
    /// <returns>The display name as a string.</returns>
    public string GetCharacterDisplayName(CharacterSlot characterSlot)
    {
        return characterSlot switch
        {
            CharacterSlot.Shito => "Shito",
            CharacterSlot.Vitruvian_Man => "Vitruvian Man",
            CharacterSlot.Lady_with_Ermine => "Lady with Ermine",
            CharacterSlot.Musician => "The Musician",
            CharacterSlot.Monna_Lisa => "Mona Lisa",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Gets the role description for a character slot.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to get the role for.</param>
    /// <returns>The role description as a string.</returns>
    public string GetCharacterRole(CharacterSlot characterSlot)
    {
        return characterSlot switch
        {
            CharacterSlot.Shito => "Main Character / Protagonist",
            CharacterSlot.Vitruvian_Man => "Scholar / Mathematician",
            CharacterSlot.Lady_with_Ermine => "Noble / Diplomat",
            CharacterSlot.Musician => "Musician / Explorer",
            CharacterSlot.Monna_Lisa => "Mystery / Strategist",
            _ => "Unknown Role"
        };
    }

    /// <summary>
    /// Gets the description for a character slot.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot to get the description for.</param>
    /// <returns>The character description as a string.</returns>
    public string GetCharacterDescription(CharacterSlot characterSlot)
    {
        return characterSlot switch
        {
            CharacterSlot.Shito => "The main protagonist of our Renaissance adventure",
            CharacterSlot.Vitruvian_Man => "Leonardo's representation of ideal human proportions",
            CharacterSlot.Lady_with_Ermine => "Portrait of Cecilia Gallerani, refined court lady",
            CharacterSlot.Musician => "Portrait of a young musician, symbol of the arts",
            CharacterSlot.Monna_Lisa => "The most enigmatic portrait of the Renaissance",
            _ => "Unknown"
        };
    }
}