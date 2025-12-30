// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Fighters/Hero.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Represents a playable hero character in battle.
/// Extends the base Fighter class to add hero-specific initialization,
/// primarily loading unique abilities from Resources.
/// </summary>
public class Hero : Fighter
{
    /// <summary>
    /// Initializes the Hero with base stats and loads its specific abilities from Resources.
    /// </summary>
    /// <param name="characterData">The CharacterData scriptable object containing the hero's base identity and stats.</param>
    public override void Initialize(CharacterData characterData)
    {
        // First, call the base method to set up all the common stats and initialize the abilities list.
        base.Initialize(characterData);
        // Construct the path to the hero's ability prefabs in Resources
        string abilityPath = "BattleAbilities/" + characterData.characterName;
        var abilityPrefabs = Resources.LoadAll<GameObject>(abilityPath);

        // Warn if no abilities are found for this hero
        if (abilityPrefabs.Length == 0)
        {
            Debug.LogWarning($"No abilities found for {characterData.characterName} in 'Resources/{abilityPath}'.");
        }

        // Instantiate runtime ability objects from each prefab found
        foreach (var prefab in abilityPrefabs)
        {
            var holder = prefab.GetComponent<AbilityDataHolder>();
            if (holder != null && holder.Data != null)
            {
                // Create a runtime instance of the ability's data
                var runtimeData = Instantiate(holder.Data);
                // Create a hidden GameObject to host the runtime Ability component
                var go = new GameObject(runtimeData.Name + " (Runtime)");
                go.hideFlags = HideFlags.HideAndDontSave;
                var ability = go.AddComponent<Ability>();
                ability.Initialize(runtimeData);
                abilities.Add(ability); // Add to the list created by the base class
            }
        }
    }
}