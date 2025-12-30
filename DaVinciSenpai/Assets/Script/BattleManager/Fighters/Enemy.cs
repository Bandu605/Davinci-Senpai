// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Fighters/Enemy.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Represents an enemy combatant in battle.
/// Handles initialization specific to enemies, loading their portrait and abilities from resources.
/// </summary>
public class Enemy : Fighter
{
    // Path in Resources folder where enemy portrait sprites are stored
    private const string PortraitResourcePath = "Portraits/";
    /// <summary>
    /// Initializes the Enemy fighter using data from an EnemyData object.
    /// Sets up character data, loads portrait, and instantiates abilities from Resources.
    /// </summary>
    /// <param name="enemyData">The ScriptableObject containing enemy configuration data.</param>
    public void Initialize(EnemyData enemyData)
    {
        // ===== PORTRAIT LOADING =====
        // Attempt to load the enemy's portrait sprite from Resources
        Sprite enemyPortrait = Resources.Load<Sprite>(PortraitResourcePath + enemyData.enemyName);
        if (enemyPortrait == null)
        {
            Debug.LogWarning($"Portrait for '{enemyData.enemyName}' not found in 'Resources/{PortraitResourcePath}'.");
        }

        // ===== CHARACTER DATA SETUP =====
        // Create CharacterData container from EnemyData
        var characterData = new CharacterData
        {
            characterName = enemyData.enemyName,
            level = enemyData.level,
            baseStats = new CharacterStats(enemyData.baseStats),
            characterAbilities = enemyData.enemyAbilities,
            equipmentStats = new CharacterStats(), // Enemies typically have no equipment
            portrait = enemyPortrait
        };

        // Call base class initialization to set up core fighter properties
        base.Initialize(characterData);

        // ===== ABILITY LOADING =====
        // Path to load ability prefabs for this specific enemy
        string abilityPath = "BattleAbilities/" + characterData.characterName;
        var abilityPrefabs = Resources.LoadAll<GameObject>(abilityPath);

        if (abilityPrefabs.Length == 0)
        {
            Debug.LogWarning($"No abilities found for {characterData.characterName} in 'Resources/{abilityPath}'.");
        }

        // Instantiate each ability from loaded prefabs
        foreach (var prefab in abilityPrefabs)
        {
            var holder = prefab.GetComponent<AbilityDataHolder>();
            if (holder != null && holder.Data != null)
            {
                // Create runtime instance of ability data
                var runtimeData = Instantiate(holder.Data);

                // Create GameObject to host the Ability component
                var go = new GameObject(runtimeData.Name + " (Runtime)");
                go.hideFlags = HideFlags.HideAndDontSave; // Hide from editor to reduce clutter

                // Add and initialize Ability component
                var ability = go.AddComponent<Ability>();
                ability.Initialize(runtimeData);

                // Add to the abilities list created by the base Fighter class
                abilities.Add(ability);
            }
        }
    }
}