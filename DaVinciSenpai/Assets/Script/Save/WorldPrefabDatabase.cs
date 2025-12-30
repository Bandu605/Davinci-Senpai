// -----------------------------------------------------------------------------------------
// File: Script/Save/WorldPrefabDatabase.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Database dei prefab del mondo, indicizzati per PrefabID (SaveableEntity.PrefabID).
/// Ora espone anche un helper per trovare un BasePickable dato un itemID.
/// </summary>
[CreateAssetMenu(menuName = "World/World Prefab Database", fileName = "WorldPrefabDatabase")]
public class WorldPrefabDatabase : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [Tooltip("Deve combaciare con SaveableEntity.PrefabID")]
        public string prefabID;

        [Tooltip("Prefab da instanziare quando si carica questo prefabID")]
        public GameObject prefab;
    }

    [SerializeField]
    private List<Entry> entries = new List<Entry>();

    private Dictionary<string, GameObject> lookup;

    private void OnEnable()
    {
        BuildLookup();
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

        foreach (var e in entries)
        {
            if (string.IsNullOrWhiteSpace(e.prefabID) || e.prefab == null)
                continue;

            if (!lookup.ContainsKey(e.prefabID))
            {
                lookup.Add(e.prefabID, e.prefab);
            }
            else
            {
                Debug.LogWarning($"[WorldPrefabDatabase] Duplicato prefabID '{e.prefabID}' rilevato. Ignoro il duplicato.");
            }
        }
    }

    /// <summary>
    /// Ritorna il prefab associato a un certo prefabID (SaveableEntity.PrefabID).
    /// </summary>
    public GameObject GetPrefab(string prefabID)
    {
        if (string.IsNullOrWhiteSpace(prefabID))
            return null;

        if (lookup == null || lookup.Count == 0)
        {
            BuildLookup();
        }

        if (lookup.TryGetValue(prefabID, out var prefab))
            return prefab;

        return null;
    }

    /// <summary>
    /// ✅ AGGIUNTA NECESSARIA: GameSaveManager usa GetPrefabByID
    /// Wrapper diretto su GetPrefab().
    /// </summary>
    public GameObject GetPrefabByID(string prefabID)
    {
        return GetPrefab(prefabID);
    }

    /// <summary>
    /// 🔍 NUOVO: ritorna il BasePickable "template" per un certo itemID, cercando tra tutti i prefab registrati.
    /// Lo usiamo nel GameSaveManager per ricostruire icona e stats degli oggetti in inventario.
    /// </summary>
    public BasePickable GetPickableByItemID(int itemID)
    {
        foreach (var entry in entries)
        {
            if (entry.prefab == null) continue;

            BasePickable pickable = entry.prefab.GetComponent<BasePickable>();
            if (pickable != null && pickable.ItemID == itemID)
            {
                return pickable;
            }
        }

        return null;
    }

#if UNITY_EDITOR
    // ==============================
    //   STRUMENTI EDITOR (REBUILD)
    // ==============================

    public void Editor_RebuildFromProject()
    {
        entries.Clear();

        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        int totalPrefabs = guids.Length;
        int processed = 0;
        int added = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                continue;

            processed++;

            SaveableEntity saveable = prefab.GetComponent<SaveableEntity>();
            if (saveable == null)
                continue;

            string id = saveable.PrefabID;
            if (string.IsNullOrWhiteSpace(id))
            {
                id = prefab.name;
                Debug.LogWarning(
                    $"[WorldPrefabDatabase] Prefab '{prefab.name}' ha SaveableEntity ma PrefabID vuoto. Uso nome oggetto come ID: '{id}'");
            }

            if (entries.Exists(e => string.Equals(e.prefabID, id, StringComparison.OrdinalIgnoreCase)))
            {
                Debug.LogWarning(
                    $"[WorldPrefabDatabase] prefabID duplicato '{id}' trovato nel prefab '{prefab.name}'. Ignoro questo prefab.");
                continue;
            }

            entries.Add(new Entry
            {
                prefabID = id,
                prefab = prefab
            });

            added++;
        }

        BuildLookup();
        EditorUtility.SetDirty(this);

        Debug.Log(
            $"[WorldPrefabDatabase] Ricostruito automaticamente.\n" +
            $"    Prefab totali scansionati: {totalPrefabs}\n" +
            $"    Prefab con SaveableEntity: {processed}\n" +
            $"    Entries aggiunte: {added}"
        );
    }
}

public static class WorldPrefabDatabaseTools
{
    private const string DB_RESOURCE_NAME = "WorldPrefabDatabase";

    [MenuItem("Tools/World/Rebuild World Prefab Database")]
    public static void RebuildDatabase()
    {
        WorldPrefabDatabase db = Resources.Load<WorldPrefabDatabase>(DB_RESOURCE_NAME);
        if (db == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:WorldPrefabDatabase");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                db = AssetDatabase.LoadAssetAtPath<WorldPrefabDatabase>(path);
            }
        }

        if (db == null)
        {
            Debug.LogError(
                "[WorldPrefabDatabaseTools] WorldPrefabDatabase non trovato.\n" +
                "Crea l'asset con Create → World → World Prefab Database e (consigliato) mettilo in Resources/WorldPrefabDatabase.asset");
            return;
        }

        db.Editor_RebuildFromProject();
        AssetDatabase.SaveAssets();
        Debug.Log("[WorldPrefabDatabaseTools] Database ricostruito e salvato.");
    }
}
#endif
