// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleInitializer/BattlePostActionRouter.cs
// Version: beta 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Router statico: dice al sistema battaglia cosa fare DOPO la fine della battle.
/// IMPORTANTISSIMO: va configurato PRIMA di iniziare la battaglia.
/// </summary>
public static class BattlePostActionRouter
{
    /// <summary>
    /// Azioni possibili dopo la battaglia.
    /// </summary>
    public enum PostBattleAction
    {
        ReturnToMap,        // Torna al roaming (default)
        AdvanceWorld,       // Avanza al mondo successivo (WorldQuestManager.AdvanceToNextWorld)
        LoadSpecificScene   // Carica una scena specifica (es. ClosingScene) + opzionale quest update
    }

    /// <summary> Azione da eseguire dopo la battaglia. </summary>
    public static PostBattleAction NextAction { get; private set; } = PostBattleAction.ReturnToMap;

    // -----------------------------
    // Optional payload per LoadSpecificScene
    // -----------------------------

    /// <summary> Nome scena da caricare se NextAction == LoadSpecificScene. </summary>
    public static string SceneTarget { get; private set; } = string.Empty;

    /// <summary>
    /// Stringa quest update nel formato: "questID:objectiveID:progress"
    /// Esempio: "labyrinth_escape:defeat_rac:1"
    /// </summary>
    public static string QuestUpdate { get; private set; } = string.Empty;

    /// <summary>
    /// Se non vuoto, completa la quest con questo questID dopo la vittoria.
    /// </summary>
    public static string CompleteQuestID { get; private set; } = string.Empty;

    /// <summary>
    /// Imposta l’azione generica post-battaglia.
    /// </summary>
    public static void SetNextAction(PostBattleAction action)
    {
        NextAction = action;
        Debug.Log($"[BattlePostActionRouter] NextAction impostato a: {action}");
    }

    /// <summary>
    /// Configura: dopo WIN -> AdvanceWorld
    /// </summary>
    public static void ConfigureForWorldAdvancement()
    {
        NextAction = PostBattleAction.AdvanceWorld;
        SceneTarget = string.Empty;
        QuestUpdate = string.Empty;
        CompleteQuestID = string.Empty;

        Debug.Log("[BattlePostActionRouter] Configurato: AdvanceWorld");
    }

    /// <summary>
    /// Configura: dopo battle normale -> ReturnToMap
    /// </summary>
    public static void ConfigureForNormalBattle()
    {
        NextAction = PostBattleAction.ReturnToMap;
        SceneTarget = string.Empty;
        QuestUpdate = string.Empty;
        CompleteQuestID = string.Empty;

        Debug.Log("[BattlePostActionRouter] Configurato: ReturnToMap");
    }

    /// <summary>
    /// Configura: dopo WIN -> carica una scena specifica + (opzionale) aggiorna/completa quest.
    /// </summary>
    public static void ConfigureForLoadSpecificScene(string sceneName, string questUpdate = "", string completeQuestID = "")
    {
        NextAction = PostBattleAction.LoadSpecificScene;
        SceneTarget = sceneName ?? string.Empty;
        QuestUpdate = questUpdate ?? string.Empty;
        CompleteQuestID = completeQuestID ?? string.Empty;

        Debug.Log($"[BattlePostActionRouter] NextAction impostato a: {NextAction}");
        Debug.Log($"[BattlePostActionRouter] SceneTarget='{SceneTarget}', QuestUpdate='{QuestUpdate}', CompleteQuest='{CompleteQuestID}'");
    }

    /// <summary>
    /// Reset completo: torna a ReturnToMap e pulisce payload.
    /// </summary>
    public static void Reset()
    {
        Debug.Log($"[BattlePostActionRouter] RESET da {NextAction} a ReturnToMap");

        NextAction = PostBattleAction.ReturnToMap;
        SceneTarget = string.Empty;
        QuestUpdate = string.Empty;
        CompleteQuestID = string.Empty;
    }
}
