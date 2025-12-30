// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Core/QuestData.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using UnityEngine;


/// <summary>
/// Classe serializzabile che rappresenta una quest completa nel sistema di missioni.
/// Contiene tutti i dati necessari per gestire lo stato, progressi e ricompense di una missione.
/// </summary>
/// <remarks>
/// Quest è il componente principale del sistema di missioni, progettato per essere:
/// - Serializzabile per salvataggi e caricamenti
/// - Estensibile con diversi tipi di obiettivi
/// - Auto-contenente con tutti i dati necessari per il tracking
/// - Integrabile con sistemi di ricompensa e progressione
/// </remarks>
[System.Serializable]
public class Quest
{
    // ===================================
    // BASIC QUEST DATA
    // ===================================

    [Tooltip("Identificatore univoco della quest. Usato per riferimento nei sistemi.")]
    public string questID;

    [Tooltip("Nome della quest mostrato al giocatore.")]
    public string questName;

    [Tooltip("Descrizione dettagliata della quest.")]
    [TextArea(3, 5)]
    public string questDescription;

    // ===================================
    // QUEST TYPE & STATUS
    // ===================================

    [Tooltip("Tipo di quest che determina priorità e comportamento.")]
    public QuestType questType;

    [Tooltip("Stato corrente della quest nel ciclo di vita.")]
    public QuestStatus status = QuestStatus.NotStarted;

    // ===================================
    // QUEST OBJECTIVES
    // ===================================

    [Tooltip("Lista degli obiettivi che compongono la quest.")]
    public List<QuestObjective> objectives = new List<QuestObjective>();

    [Tooltip("Lista di ID di quest che devono essere completate prima che questa possa iniziare.")]
    public List<string> prerequisiteQuestIDs = new List<string>();

    // ===================================
    // QUEST PROGRESSION
    // ===================================

    [Tooltip("ID della quest che si avvia automaticamente dopo il completamento di questa.")]
    public string nextQuestID;

    [Tooltip("Ricompense assegnate al completamento della quest.")]
    public QuestRewards rewards;

    // ===================================
    // RUNTIME DATA (not serialized in saves)
    // ===================================

    [System.NonSerialized]
    public float startTime;

    [System.NonSerialized]
    public float completionTime;

    // ===================================
    // PUBLIC METHODS - QUEST LIFECYCLE
    // ===================================

    /// <summary>
    /// Avvia la quest, attivando tutti i suoi obiettivi
    /// </summary>
    /// <remarks>
    /// Metodo chiave che inizializza lo stato della quest e registra il tempo di inizio.
    /// Tutti gli obiettivi vengono automaticamente impostati come attivi.
    /// </remarks>
    public void StartQuest()
    {
        status = QuestStatus.Active;
        startTime = Time.time;

        foreach (var objective in objectives)
        {
            objective.isActive = true;
        }
    }

    /// <summary>
    /// Completa la quest, registrando il tempo di completamento
    /// </summary>
    /// <remarks>
    /// Imposta lo stato a Completed e salva il timestamp per statistiche e tracking.
    /// </remarks>
    public void CompleteQuest()
    {
        status = QuestStatus.Completed;
        completionTime = Time.time;
    }

    // ===================================
    // PUBLIC METHODS - OBJECTIVE MANAGEMENT
    // ===================================

    /// <summary>
    /// Recupera un obiettivo specifico per ID
    /// </summary>
    /// <param name="objectiveID">ID dell'obiettivo da recuperare</param>
    /// <returns>L'obiettivo trovato o null se non esiste</returns>
    public QuestObjective GetObjective(string objectiveID)
    {
        return objectives.FirstOrDefault(o => o.objectiveID == objectiveID);
    }

    /// <summary>
    /// Verifica se tutti gli obiettivi della quest sono completati
    /// </summary>
    /// <returns>True se tutti gli obiettivi sono completati, False altrimenti</returns>
    public bool AreAllObjectivesCompleted()
    {
        return objectives.All(o => o.IsCompleted);
    }

    /// <summary>
    /// Calcola la percentuale di completamento della quest
    /// </summary>
    /// <returns>Percentuale di completamento (0-100%) basata sugli obiettivi completati</returns>
    public float GetCompletionPercentage()
    {
        if (objectives.Count == 0) return 0f;

        int completedCount = objectives.Count(o => o.IsCompleted);
        return (float)completedCount / objectives.Count * 100f;
    }

    // ===================================
    // PUBLIC METHODS - VALIDATION
    // ===================================

    /// <summary>
    /// Verifica se la quest è pronta per essere avviata
    /// </summary>
    /// <param name="completedQuestIDs">Lista di ID di quest già completate dal giocatore</param>
    /// <returns>True se tutti i prerequisiti sono soddisfatti, False altrimenti</returns>
    public bool CanStart(List<string> completedQuestIDs)
    {
        if (status != QuestStatus.NotStarted)
            return false;

        foreach (var prereqID in prerequisiteQuestIDs)
        {
            if (!completedQuestIDs.Contains(prereqID))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Verifica se la quest può essere completata
    /// </summary>
    /// <returns>True se tutti gli obiettivi sono completati e la quest è attiva</returns>
    public bool CanComplete()
    {
        return status == QuestStatus.Active && AreAllObjectivesCompleted();
    }

    // ===================================
    // PUBLIC METHODS - UTILITY
    // ===================================

    /// <summary>
    /// Ottiene il tempo trascorso dall'inizio della quest
    /// </summary>
    /// <returns>Tempo in secondi, o -1 se la quest non è iniziata</returns>
    public float GetElapsedTime()
    {
        if (status == QuestStatus.NotStarted)
            return -1f;

        if (status == QuestStatus.Completed)
            return completionTime - startTime;

        return Time.time - startTime;
    }

    /// <summary>
    /// Ottiene il numero di obiettivi completati
    /// </summary>
    /// <returns>Conteggio degli obiettivi completati</returns>
    public int GetCompletedObjectivesCount()
    {
        return objectives.Count(o => o.IsCompleted);
    }

    /// <summary>
    /// Ottiene il numero totale di obiettivi
    /// </summary>
    /// <returns>Totale obiettivi nella quest</returns>
    public int GetTotalObjectivesCount()
    {
        return objectives.Count;
    }

    /// <summary>
    /// Ottiene una descrizione formattata del progresso corrente
    /// </summary>
    /// <returns>Stringa formattata "X/Y obiettivi completati"</returns>
    public string GetProgressDescription()
    {
        return $"{GetCompletedObjectivesCount()}/{GetTotalObjectivesCount()} obiettivi completati";
    }

    /// <summary>
    /// Ottiene una copia sicura della quest per salvataggi
    /// </summary>
    /// <returns>Nuova istanza di Quest con gli stessi dati</returns>
    /// <remarks>
    /// Utile per creare copie senza riferimenti agli oggetti runtime
    /// </remarks>
    public Quest CloneForSave()
    {
        Quest clone = new Quest
        {
            questID = questID,
            questName = questName,
            questDescription = questDescription,
            questType = questType,
            status = status,
            nextQuestID = nextQuestID,
            rewards = rewards?.Clone()
        };

        // Clone degli obiettivi
        foreach (var objective in objectives)
        {
            clone.objectives.Add(objective.Clone());
        }

        // Clone dei prerequisiti
        clone.prerequisiteQuestIDs = new List<string>(prerequisiteQuestIDs);

        return clone;
    }

    // ===================================
    // DEBUG METHODS
    // ===================================

    /// <summary>
    /// Logga informazioni dettagliate sulla quest per debugging
    /// </summary>
    public void DebugLogQuestInfo()
    {
        Debug.Log($"=== QUEST DEBUG: {questName} ({questID}) ===");
        Debug.Log($"Type: {questType}, Status: {status}");
        Debug.Log($"Description: {questDescription}");
        Debug.Log($"Prerequisites: {prerequisiteQuestIDs.Count}");
        Debug.Log($"Objectives: {objectives.Count} total, {GetCompletedObjectivesCount()} completed");
        Debug.Log($"Completion: {GetCompletionPercentage():F1}%");
        Debug.Log($"Next Quest: {nextQuestID}");

        if (rewards != null)
        {
            Debug.Log($"Rewards: {rewards.xp} XP, {rewards.gold} Gold, {rewards.items?.Count ?? 0} Items");
        }

        Debug.Log("Objectives Details:");
        foreach (var objective in objectives)
        {
            Debug.Log($"  - {objective.objectiveDescription}: {objective.currentProgress}/{objective.requiredAmount} " +
                     $"(Active: {objective.isActive}, Completed: {objective.IsCompleted})");
        }
    }
}