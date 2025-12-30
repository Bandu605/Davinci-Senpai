// -----------------------------------------------------------------------------------------
// File: Script/LevelSystem/XPProgression.cs
// Version: beta 1.0.0 (restored compatible version)
// Author: Lorenzo
// -----------------------------------------------------------------------------------------

using System;
using UnityEngine;

/// <summary>
/// ScriptableObject che definisce la progressione XP del giocatore.
/// Contiene la lista dei livelli e l'XP totale richiesta per raggiungerli.
/// </summary>
/// <remarks>
/// ⚠️ COMPATIBILITÀ
/// Questo file è scritto ESATTAMENTE per funzionare con:
/// XPProgressionCreator.cs
/// che usa:
/// - asset.levels
/// - XPLevelData.totalXPRequired
/// </remarks>
[CreateAssetMenu(menuName = "Level System/XP Progression", fileName = "XPProgression")]
public class XPProgression : ScriptableObject
{
    // ===================================
    // LEVEL DATA
    // ===================================

    [Tooltip("Lista dei livelli e XP totale richiesta")]
    public XPLevelData[] levels;
}

/// <summary>
/// Dati di un singolo livello della progressione XP.
/// </summary>
[Serializable]
public class XPLevelData
{
    [Tooltip("Numero del livello")]
    public int level;

    [Tooltip("XP totale richiesta per raggiungere questo livello")]
    public int totalXPRequired;
}
