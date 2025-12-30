// -----------------------------------------------------------------------------------------
// File: Script/Abilities/HelpersPrefabGeneration/AbilityDataHolder.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// MonoBehaviour component that holds a reference to an AbilityData ScriptableObject.
/// Provides a method to create temporary runtime instances of the Ability from the stored data.
/// Used primarily in the ability prefab generation pipeline.
/// </summary>
public class AbilityDataHolder : MonoBehaviour
{
    [Tooltip("Reference to the AbilityData asset used to create runtime Ability clones.")]
    public AbilityData Data; // The base AbilityData asset for ability creation
                             /// <summary>
                             /// Creates a runtime, temporary Ability initialized from the stored AbilityData.
                             /// The returned Ability's GameObject is hidden and should be cleaned up with Ability.DestroyTemporary(...)
                             /// </summary>
                             /// <param name="parent">Optional parent Transform for the created ability GameObject.</param>
                             /// <returns>A new runtime Ability instance, or null if Data is null.</returns>
    public Ability CreateRuntimeAbility(Transform parent = null)
    {
        if (Data == null) return null;

        // Clone the ScriptableObject data for runtime modification safety
        var runtimeData = Object.Instantiate(Data);
        runtimeData.name = Data.name + "_RuntimeClone";

        // Create the Ability GameObject and component
        var go = new GameObject(runtimeData.Name ?? runtimeData.name);
        if (parent != null) go.transform.SetParent(parent);
        var ability = go.AddComponent<Ability>();
        ability.Initialize(runtimeData);

        // Hide the GameObject to prevent scene clutter
        go.hideFlags = HideFlags.HideAndDontSave;
        return ability;
    }
}