// -----------------------------------------------------------------------------------------
// File: Script/Abilities/Ability.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Core MonoBehaviour component representing a usable ability in battle.
/// Implements IAbility for battle system integration and ICloneable for runtime duplication.
/// Can be initialized from either an AbilityData ScriptableObject or explicit parameters.
/// </summary>
[Serializable]
public class Ability : MonoBehaviour, IAbility, ICloneable
{
    /// <summary>
    /// Display name of the ability.
    /// </summary>
    public string Name { get; private set; }
    /// <summary>
    /// Flavor text or functional description of the ability.
    /// </summary>
    public string Description { get; private set; }

    /// <summary>
    /// Which player character slot (e.g., Warrior, Mage) owns this ability. Default is None.
    /// </summary>
    public CharacterSlot Owner { get; private set; } = CharacterSlot.None;

    /// <summary>
    /// Which enemy character type owns this ability. Default is None.
    /// </summary>
    public EnemyCharacter EnemyOwner { get; private set; } = EnemyCharacter.None;

    /// <summary>
    /// Category of the ability (e.g., Attack, Defense, Support).
    /// </summary>
    public AbilityType Type { get; private set; }

    /// <summary>
    /// Whether the ability is currently available for use (unlocked in progression).
    /// </summary>
    public bool IsUnlocked { get; set; } = false;

    /// <summary>
    /// List of logical effects that this ability applies when used.
    /// </summary>
    public List<Effect> Effects { get; private set; }

    // ===== INITIALIZATION =====

    /// <summary>
    /// Initializes the ability from an AbilityData ScriptableObject asset.
    /// </summary>
    /// <param name="abilityData">The source AbilityData asset containing ability configuration.</param>
    public void Initialize(AbilityData abilityData)
    {
        Name = abilityData.Name;
        Description = abilityData.Description;
        Owner = abilityData.Owner;
        Type = abilityData.Type;
        Effects = new List<Effect>();
        if (abilityData.Effects != null)
        {
            foreach (var effect in abilityData.Effects)
            {
                Effects.Add((Effect)effect.Clone());
            }
        }
    }

    /// <summary>
    /// Initializes the ability from explicit parameter values.
    /// </summary>
    /// <param name="name">Display name of the ability.</param>
    /// <param name="description">Flavor or functional description.</param>
    /// <param name="owner">Player character slot that owns this ability.</param>
    /// <param name="type">Category of the ability.</param>
    /// <param name="isUnlocked">Whether the ability is unlocked.</param>
    /// <param name="effects">List of effects this ability applies.</param>
    public void Initialize(string name, string description, CharacterSlot owner,
        AbilityType type, bool isUnlocked, List<Effect> effects)
    {
        Name = name;
        Description = description;
        Owner = owner;
        Type = type;
        IsUnlocked = isUnlocked;
        Effects = new List<Effect>();
        if (effects != null)
        {
            foreach (Effect effect in effects)
            {
                Effects.Add((Effect)effect.Clone());
            }
        }
    }

    // ===== CLONING =====

    /// <summary>
    /// Creates a deep clone of this Ability as a new GameObject with a hidden flag.
    /// Used for battle system to create temporary, modifiable instances.
    /// </summary>
    /// <returns>A cloned Ability component on a new hidden GameObject.</returns>
    public object Clone()
    {
        var go = new GameObject(this.Name + "_Battle_Clone");
        var clone = go.AddComponent<Ability>();
        clone.Initialize(Name, Description, Owner, Type, IsUnlocked, Effects);
        go.hideFlags = HideFlags.HideAndDontSave; // keep it out of the scene hierarchy and mark as temporary
        return clone;
    }

    // ===== CLEANUP =====

    /***
     * Since cloned abilities are used for the battle system during fights,
     * the cloned ones need to be destroyed after the battle is over to avoid memory leaks.
     * Adding instance and static destroyers to be called from outside.
     */

    /// <summary>
    /// Instance helper to destroy this temporary clone safely.
    /// Checks if in play mode or editor mode for appropriate destruction method.
    /// </summary>
    public void DestroyTemporary()
    {
        if (gameObject == null) return;
        if (Application.isPlaying)
            Destroy(gameObject);
        else
            DestroyImmediate(gameObject);
    }

    /// <summary>
    /// Static helper to destroy a temporary ability clone (null-safe).
    /// Checks if in play mode or editor mode for appropriate destruction method.
    /// </summary>
    /// <param name="temp">The temporary Ability instance to destroy.</param>
    public static void DestroyTemporary(Ability temp)
    {
        if (temp == null) return;
        var go = temp.gameObject;
        if (go == null) return;

        if (Application.isPlaying)
            UnityEngine.Object.Destroy(go);
        else
            UnityEngine.Object.DestroyImmediate(go);
    }
}