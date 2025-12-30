// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Core/QuestObjective.cs
// Version: beta 1.1.1 (compatibility patch)
// Modified By: Lorenzo + compat patch
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Classe che rappresenta un singolo obiettivo all'interno di una quest.
/// </summary>
/// <remarks>
/// COMPATIBILITÀ NOMI CAMPI:
/// Nel progetto alcuni script usano:
/// - description / targetProgress
/// e altri usano:
/// - objectiveDescription / requiredAmount
///
/// Questa classe espone entrambi (alias) senza duplicare i dati.
/// </remarks>
[System.Serializable]
public class QuestObjective
{
    // ===================================
    // BASIC DATA
    // ===================================

    [Tooltip("Identificatore univoco dell'obiettivo all'interno della quest")]
    public string objectiveID;

    // --- Nome "nuovo" usato da vari script (HUD/Save/Manager) ---
    [Tooltip("Descrizione testuale dell'obiettivo mostrata al giocatore (nome: description)")]
    public string description;

    // --- Alias del vecchio nome ---
    public string objectiveDescription
    {
        get => description;
        set => description = value;
    }

    // ===================================
    // PROGRESS TRACKING
    // ===================================

    [Tooltip("Tipo di obiettivo che determina il comportamento di tracking")]
    public ObjectiveType type = ObjectiveType.Simple;

    [Tooltip("Progresso corrente verso il completamento")]
    public int currentProgress;

    // --- Nome "nuovo" usato da vari script ---
    [Tooltip("Quantità target richiesta per il completamento (nome: targetProgress)")]
    public int targetProgress = 1;

    // --- Alias del vecchio nome ---
    public int requiredAmount
    {
        get => targetProgress;
        set => targetProgress = Mathf.Max(1, value);
    }

    // ===================================
    // STATE FLAGS
    // ===================================

    [Tooltip("Indica se l'obiettivo è attualmente attivo e tracciabile")]
    public bool isActive;

    [Tooltip("Se true, l'obiettivo è opzionale e non blocca il completamento della quest")]
    public bool isOptional;

    [Tooltip("Se true, il giocatore è già stato notificato dell'obiettivo")]
    public bool wasNotified;

    // ===================================
    // PROPERTIES
    // ===================================

    /// <summary>
    /// Indica se l'obiettivo è stato completato.
    /// </summary>
    public bool IsCompleted => currentProgress >= Mathf.Max(1, targetProgress);

    // ===================================
    // PUBLIC METHODS - PROGRESS MANAGEMENT
    // ===================================

    /// <summary>
    /// Aumenta il progresso dell'obiettivo.
    /// </summary>
    public bool AddProgress(int amount = 1)
    {
        if (!isActive || IsCompleted)
            return false;

        int target = Mathf.Max(1, targetProgress);
        currentProgress = Mathf.Min(currentProgress + amount, target);

        bool justCompleted = IsCompleted;

        if (justCompleted)
            Debug.Log($"🎯 Objective {objectiveID} completed!");

        return justCompleted;
    }

    /// <summary>
    /// Imposta direttamente il progresso dell'obiettivo.
    /// </summary>
    public void SetProgress(int progress)
    {
        if (!isActive)
            return;

        int target = Mathf.Max(1, targetProgress);
        currentProgress = Mathf.Clamp(progress, 0, target);

        if (IsCompleted)
            Debug.Log($"🎯 Objective {objectiveID} completed via direct set!");
    }

    /// <summary>
    /// Reset del progresso dell'obiettivo allo stato iniziale.
    /// </summary>
    public void ResetProgress()
    {
        currentProgress = 0;
        isActive = false;
        wasNotified = false;
    }

    // ===================================
    // PUBLIC METHODS - UTILITY
    // ===================================

    /// <summary>
    /// Ottiene una stringa descrittiva del progresso corrente.
    /// </summary>
    public string GetProgressString()
    {
        switch (type)
        {
            case ObjectiveType.Simple:
                return IsCompleted ? "✅ Complete" : "⏳ In Progress";
            default:
                return $"{currentProgress}/{Mathf.Max(1, targetProgress)}";
        }
    }

    /// <summary>
    /// Calcola la percentuale di completamento (0..100).
    /// </summary>
    public float GetCompletionPercentage()
    {
        int target = Mathf.Max(1, targetProgress);
        return Mathf.Clamp01((float)currentProgress / target) * 100f;
    }

    /// <summary>
    /// Progresso rimanente per completare.
    /// </summary>
    public int GetRemainingProgress()
    {
        int target = Mathf.Max(1, targetProgress);
        return Mathf.Max(0, target - currentProgress);
    }

    /// <summary>
    /// Crea una copia sicura dell'obiettivo (utile per salvataggi).
    /// </summary>
    public QuestObjective Clone()
    {
        return new QuestObjective
        {
            objectiveID = objectiveID,
            description = description,
            type = type,
            currentProgress = currentProgress,
            targetProgress = targetProgress,
            isActive = isActive,
            isOptional = isOptional,
            wasNotified = wasNotified
        };
    }

    /// <summary>
    /// Verifica se l'obiettivo è valido.
    /// </summary>
    public bool IsValid()
    {
        if (string.IsNullOrEmpty(objectiveID))
        {
            Debug.LogWarning("⚠️ Objective has empty ID");
            return false;
        }

        if (Mathf.Max(1, targetProgress) <= 0)
        {
            Debug.LogWarning($"⚠️ Objective {objectiveID} has invalid targetProgress: {targetProgress}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Log dettagliato per debugging.
    /// </summary>
    public void DebugLogObjectiveInfo()
    {
        Debug.Log($"=== OBJECTIVE DEBUG: {objectiveID} ===");
        Debug.Log($"Description: {description}");
        Debug.Log($"Type: {type}, Target: {Mathf.Max(1, targetProgress)}, Current: {currentProgress}");
        Debug.Log($"Status: {(IsCompleted ? "✅ COMPLETED" : "⏳ IN PROGRESS")}");
        Debug.Log($"Active: {isActive}, Optional: {isOptional}, Notified: {wasNotified}");
        Debug.Log($"Progress: {GetProgressString()} ({GetCompletionPercentage():F1}%)");
    }
}

// ===================================
// SUPPORTING CLASSES (come prima, nello stesso file)
// ===================================

/// <summary>
/// Ricompense per il completamento di una quest.
/// </summary>
/// <remarks>
/// COMPATIBILITÀ NOMI CAMPI:
/// Alcuni script usano:
/// - goldReward / itemRewards
/// Altri usano:
/// - gold / items / xp
///
/// Qui esponiamo entrambi tramite alias.
/// </remarks>
[System.Serializable]
public class QuestRewards
{
    // --- Nuovi nomi (usati da altri file) ---
    [Tooltip("Quantità di oro ricompensa (nome: goldReward)")]
    public int goldReward;

    [Tooltip("Lista di oggetti ricompensa (nome: itemRewards)")]
    public List<ItemReward> itemRewards = new List<ItemReward>();

    // --- Vecchi nomi (rimangono disponibili) ---
    public int gold
    {
        get => goldReward;
        set => goldReward = value;
    }

    public List<ItemReward> items
    {
        get => itemRewards;
        set => itemRewards = value ?? new List<ItemReward>();
    }

    [Tooltip("Quantità di esperienza ricompensa (legacy)")]
    public int xp;

    [Tooltip("Personaggio da sbloccare come ricompensa (se applicabile)")]
    public CharacterSlot characterUnlock = CharacterSlot.None;

    /// <summary>
    /// Applica le ricompense al giocatore (qui solo log + hook).
    /// </summary>
    public void ApplyRewards()
    {
        if (goldReward > 0)
            Debug.Log($"💰 Awarded {goldReward} gold");

        if (xp > 0)
            Debug.Log($"🌟 Awarded {xp} XP");

        foreach (var itemReward in itemRewards)
        {
            if (itemReward != null)
                itemReward.AwardToPlayer();
        }

        if (characterUnlock != CharacterSlot.None)
        {
            CharacterUnlockSystem.Instance?.UnlockCharacterThroughStory(characterUnlock);
            Debug.Log($"👥 Unlocked character: {characterUnlock}");
        }
    }

    /// <summary>
    /// Copia sicura (deep clone) per salvataggi.
    /// </summary>
    public QuestRewards Clone()
    {
        var clone = new QuestRewards
        {
            goldReward = goldReward,
            xp = xp,
            characterUnlock = characterUnlock,
            itemRewards = new List<ItemReward>()
        };

        foreach (var item in itemRewards)
        {
            if (item != null)
                clone.itemRewards.Add(item.Clone());
        }

        return clone;
    }
}

/// <summary>
/// Ricompensa in oggetti per una quest.
/// </summary>
[System.Serializable]
public class ItemReward
{
    [Tooltip("ID dell'oggetto da assegnare")]
    public int itemID;

    [Tooltip("Nome dell'oggetto (per debug)")]
    public string itemName;

    [Tooltip("Quantità dell'oggetto da assegnare")]
    public int quantity = 1;

    /// <summary>
    /// Assegna l'oggetto al giocatore (qui solo log, integra col tuo inventario).
    /// </summary>
    public void AwardToPlayer()
    {
        if (PlayerInventory.Instance != null)
        {
            Debug.Log($"🎁 Awarded {quantity}x {itemName} (ID: {itemID}) to player");
            // TODO: implementare logica reale di aggiunta item al tuo inventario
        }
        else
        {
            Debug.LogError($"❌ Cannot award item {itemName}: PlayerInventory not found");
        }
    }

    public bool IsValid()
    {
        if (itemID <= 0)
        {
            Debug.LogWarning($"⚠️ ItemReward has invalid itemID: {itemID}");
            return false;
        }

        if (quantity <= 0)
        {
            Debug.LogWarning($"⚠️ ItemReward {itemName} has invalid quantity: {quantity}");
            return false;
        }

        return true;
    }

    public ItemReward Clone()
    {
        return new ItemReward
        {
            itemID = itemID,
            itemName = itemName,
            quantity = quantity
        };
    }
}
