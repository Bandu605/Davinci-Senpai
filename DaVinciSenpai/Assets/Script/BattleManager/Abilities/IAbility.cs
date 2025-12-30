// -----------------------------------------------------------------------------------------
// File: Script/Abilities/IAbility.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Core interface defining the contract for all abilities in the battle system.
/// Provides common properties and initialization method for ability implementations.
/// </summary>
public interface IAbility
{
    // ===================================================================
    // PROPERTIES
    // ===================================================================
    /// <summary>
    /// Display name of the ability shown in UI.
    /// </summary>
    [SerializeField] string Name { get; }

    /// <summary>
    /// Descriptive text explaining the ability's effects and usage.
    /// </summary>
    [SerializeField] string Description { get; }

    /// <summary>
    /// Reference to the character slot (position) that owns this ability.
    /// Used for party positioning logic and targeting restrictions.
    /// </summary>
    [SerializeField] CharacterSlot Owner { get; }

    /// <summary>
    /// Primary classification of the ability (Attack, Defence, or Special).
    /// </summary>
    [SerializeField] public AbilityType Type { get; }

    /// <summary>
    /// List of effect definitions that this ability applies when executed.
    /// Each effect defines a specific action (damage, heal, buff, etc.).
    /// </summary>
    [SerializeField] List<Effect> Effects { get; }

    // ===================================================================
    // METHODS
    // ===================================================================

    /// <summary>
    /// Initializes the ability with data from a scriptable object or configuration.
    /// </summary>
    /// <param name="abilityData">Configuration data containing ability properties and effects.</param>
    [SerializeField]
    void Initialize(AbilityData abilityData);
}