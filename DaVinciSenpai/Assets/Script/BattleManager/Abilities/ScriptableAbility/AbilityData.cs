// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Abilities/ScriptableAbility/AbilityData.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject containing configuration data for an ability.
/// Implements ICloneable to support runtime duplication and modification.
/// Used as a data container for both player and enemy abilities.
/// </summary>
[CreateAssetMenu(fileName = "AbilityData", menuName = "Abilities/New Ability")]
public class AbilityData : ScriptableObject, ICloneable
{
    // =============================================================================
    // ABILITY INFORMATION
    // =============================================================================

    [Header("Ability Info")]
    /// <summary>
    /// Display name of the ability
    /// </summary>
    public string Name;

    /// <summary>
    /// Detailed description of the ability's effects and usage
    /// </summary>
    [TextArea]
    public string Description;

    /// <summary>
    /// Character slot that owns this ability (for player characters)
    /// </summary>
    [InspectorName("Owner Character")]
    public CharacterSlot Owner;

    /// <summary>
    /// Enemy character that uses this ability (for enemy abilities)
    /// </summary>
    public EnemyCharacter EnemyCharacter;

    /// <summary>
    /// Type/category of the ability (offensive, defensive, support, etc.)
    /// </summary>
    public AbilityType Type;

    // =============================================================================
    // EFFECTS CONFIGURATION
    // =============================================================================

    [Header("Effects Behavior")]
    /// <summary>
    /// List of effects that this ability applies when used
    /// Each effect can have different targeting and behavior
    /// </summary>
    public List<Effect> Effects = new List<Effect>();

    // =============================================================================
    // CLONING IMPLEMENTATION
    // =============================================================================

    /// <summary>
    /// Creates a deep clone of the AbilityData including all nested effects.
    /// </summary>
    /// <returns>New instance of AbilityData with copied values</returns>
    public object Clone()
    {
        return new AbilityData(this.name, this.Description, this.Owner, this.Type, this.Effects);
    }

    /// <summary>
    /// Constructor for cloning AbilityData with deep copy of effects.
    /// </summary>
    /// <param name="name">Name of the ability</param>
    /// <param name="description">Description of the ability</param>
    /// <param name="owner">Owner character slot</param>
    /// <param name="type">Ability type category</param>
    /// <param name="effects">List of effects to copy</param>
    public AbilityData(string name, string description, CharacterSlot owner, AbilityType type, List<Effect> effects)
    {
        this.Name = name;
        this.Description = description;
        this.Owner = owner;
        this.Type = type;

        // Deep copy of effects list
        this.Effects = new List<Effect>();
        foreach (Effect effect in effects)
        {
            this.Effects.Add((Effect)effect.Clone());
        }
    }
}