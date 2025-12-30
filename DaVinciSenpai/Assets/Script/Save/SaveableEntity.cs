// -----------------------------------------------------------------------------------------
// File: Script/Save/SaveableEntity.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using System;
using UnityEngine;

[DisallowMultipleComponent]
public class SaveableEntity : MonoBehaviour
{
    [Header("Save Identity")]
    [SerializeField]
    private string uniqueID;

    [SerializeField]
    private string prefabID;

    [SerializeField]
    private bool autoGenerateID = true;

    [Header("Save Options")]
    [Tooltip("Se false, questo oggetto NON viene incluso nel salvataggio del World State (spawnedObjects). " +
             "Utile per oggetti spawnati dalle quest che vuoi far rigenerare ogni volta.")]
    [SerializeField]
    private bool saveInWorldState = true;

    public bool SaveInWorldState => saveInWorldState;

    /// <summary>
    /// Permette a sistemi runtime (es. quest) di escludere/includere questo oggetto dal World Save.
    /// </summary>
    public void SetSaveInWorldState(bool value)
    {
        saveInWorldState = value;
    }

    public string UniqueID => uniqueID;
    public string PrefabID => prefabID;

    private void Awake()
    {
        // In Play Mode: se l'ID è vuoto, generiamo uno nuovo (solo se autoGenerateID è true)
        if (autoGenerateID)
        {
            if (string.IsNullOrWhiteSpace(uniqueID) || uniqueID == "0")
            {
                uniqueID = Guid.NewGuid().ToString();
            }
        }

        // Se prefabID è vuoto, assegniamo come fallback il nome dell'oggetto
        if (string.IsNullOrWhiteSpace(prefabID))
        {
            prefabID = gameObject.name;
        }
    }

    private void OnValidate()
    {
        // In Editor: assicurati che l'ID sia unico e non vuoto se autoGenerateID è attivo
        if (!Application.isPlaying && autoGenerateID)
        {
            if (string.IsNullOrWhiteSpace(uniqueID) || uniqueID == "0")
            {
                GenerateNewID();
            }
        }

        if (string.IsNullOrWhiteSpace(prefabID))
        {
            prefabID = gameObject.name;
        }
    }

    /// <summary>
    /// Genera un nuovo GUID per l'oggetto (solo in editor / design).
    /// </summary>
    public void GenerateNewID()
    {
        uniqueID = Guid.NewGuid().ToString();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    /// <summary>
    /// Forza l'assegnazione di un UniqueID specifico (usato in fase di Load).
    /// </summary>
    public void ForceSetUniqueID(string id)
    {
        uniqueID = id;
    }

    /// <summary>
    /// Imposta il PrefabID (per sicurezza quando spawni da SaveData).
    /// </summary>
    public void SetPrefabID(string id)
    {
        prefabID = id;
    }
}
