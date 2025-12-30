// -----------------------------------------------------------------------------------------
// File: Script/Abilities/HelpersPrefabGeneration/AbilityPrefabGenerator.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor utility class that automatically generates GameObject prefabs from AbilityData ScriptableObjects.
/// Each generated prefab contains an AbilityDataHolder component linking to the source AbilityData.
/// This is part of the ability prefab generation pipeline for the BattleManager system.
/// </summary>
public static class AbilityPrefabGenerator
{
    // Source folder containing AbilityData .asset files
    private const string SourceFolder = "Assets/BattleAbilities/Shadow_Wisper";
    // Destination folder where generated prefabs will be saved
    private const string DestFolder = "Assets/Prefabs/BattleAbilities/Shadow_Wisper";

    /// <summary>
    /// Menu item entry point for generating ability prefabs from AbilityData assets.
    /// Scans the source folder for .asset files, creates prefabs with AbilityDataHolder components,
    /// and saves them to the destination folder.
    /// </summary>
    [MenuItem("Tools/BattleManager/Generate Ability Prefabs (Shadow_Wisper)")]
    public static void GeneratePrefabs()
    {
        // Check if source folder exists
        if (!AssetDatabase.IsValidFolder(SourceFolder))
        {
            Debug.LogError($"Source folder not found: `{SourceFolder}`");
            return;
        }

        // Ensure destination folder structure exists
        EnsureFolderExists("Assets/Prefabs");
        EnsureFolderExists("Assets/Prefabs/BattleAbilities");
        if (!AssetDatabase.IsValidFolder(DestFolder))
            AssetDatabase.CreateFolder("Assets/Prefabs/BattleAbilities", "Shadow_Wisper");

        // Find all assets in the source folder
        var guids = AssetDatabase.FindAssets(string.Empty, new[] { SourceFolder });
        int created = 0;

        // Process each found asset
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            if (string.IsNullOrEmpty(path)) continue;

            // Filter for .asset files only
            if (!Path.GetExtension(path).Equals(".asset", System.StringComparison.OrdinalIgnoreCase)) continue;

            // Load the AbilityData asset
            var data = AssetDatabase.LoadAssetAtPath<AbilityData>(path);
            if (data == null) continue;

            // Create temporary GameObject with AbilityDataHolder
            var temp = new GameObject(data.name);
            var holder = temp.AddComponent<AbilityDataHolder>();
            holder.Data = data;

            // Define prefab path and create/update prefab
            var prefabPath = $"{DestFolder}/{data.name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existing == null)
            {
                PrefabUtility.SaveAsPrefabAssetAndConnect(temp, prefabPath, InteractionMode.UserAction);
            }
            else
            {
                PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            }

            // Clean up temporary GameObject
            Object.DestroyImmediate(temp);
            created++;
        }

        // Finalize the operation
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Generated {created} ability prefab(s) in `{DestFolder}` from `{SourceFolder}`.");
    }

    /// <summary>
    /// Ensures that a folder path exists in the project, creating any missing parent folders recursively.
    /// </summary>
    /// <param name="folder">The full folder path to ensure exists (e.g., "Assets/Prefabs/BattleAbilities").</param>
    private static void EnsureFolderExists(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;

        var parts = folder.Split('/');
        string current = parts[0];

        // Build folder path recursively
        for (int i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }
}