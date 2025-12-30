// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Abilities/AbilityList.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holds references to ability prefabs and provides runtime instantiation functionality.
/// Serves as a container for ability prefabs that must have an Ability component attached.
/// </summary>
public class AbilityList : MonoBehaviour
{
    /// <summary>
    /// List of ability prefabs. Each prefab must have an Ability component attached.
    /// </summary>
    public List<GameObject> abilityPrefabs = new List<GameObject>();

    // =============================================================================
    // ABILITY INSTANTIATION
    // =============================================================================

    /// <summary>
    /// Instantiates clones of all ability prefabs and returns their Ability components.
    /// Creates runtime instances for use in battle systems.
    /// </summary>
    /// <param name="parent">Optional parent transform for instantiated objects</param>
    /// <returns>List of Ability components from instantiated prefabs</returns>
    /// <remarks>
    /// Caller is responsible for destroying the returned GameObjects when done.
    /// Invalid prefabs (without Ability component) are automatically cleaned up.
    /// </remarks>
    public List<Ability> GetAbilityInstances(Transform parent = null)
    {
        var results = new List<Ability>();
        foreach (var prefab in abilityPrefabs)
        {
            if (prefab == null) continue;

            var go = Object.Instantiate(prefab, parent);
            var ability = go.GetComponent<Ability>();

            if (ability != null) results.Add(ability);
            else Object.DestroyImmediate(go); // cleanup invalid prefabs
        }
        return results;
    }

    // =============================================================================
    // PREFAB MANAGEMENT
    // =============================================================================

    /// <summary>
    /// Replaces the current prefab list with a new list.
    /// Primarily used by editor tools for batch prefab assignment.
    /// </summary>
    /// <param name="prefabs">New list of ability prefabs (can be null)</param>
    public void SetPrefabs(List<GameObject> prefabs)
    {
        abilityPrefabs = prefabs ?? new List<GameObject>();
    }
}