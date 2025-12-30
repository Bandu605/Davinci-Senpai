// -----------------------------------------------------------------------------------------
// File: Script/LevelSystem/LevelUp/XPProgression.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Struttura dati che rappresenta un singolo livello nella progressione XP.
/// Serializzabile per esposizione nell'Inspector di Unity.
/// </summary>
[System.Serializable]
public class XPLevelData
{
    [Tooltip("Numero del livello (1-based)")]
    public int level;

    [Tooltip("Quantità totale di XP richiesta per raggiungere questo livello")]
    public int totalXPRequired;
}

/// <summary>
/// ScriptableObject che definisce la curva di progressione dei livelli basata su XP.
/// Gestisce la mappatura tra esperienza accumulata e livello corrente del personaggio.
/// </summary>
/// <remarks>
/// Questo asset centralizza la logica di progressione, permettendo facile bilanciamento
/// e tuning senza modificare codice. Supporta fino a 100 livelli con curve personalizzabili.
/// </remarks>
[CreateAssetMenu(menuName = "RPG/Level/XP Progression")]
public class XPProgression : ScriptableObject
{
    // ===================================
    // SERIALIZED FIELDS
    // ===================================

    [Tooltip("Array di dati di progressione per ogni livello. Deve essere ordinato per livello crescente.")]
    [SerializeField] private XPLevelData[] levels;

    // ===================================
    // PUBLIC PROPERTIES
    // ===================================

    /// <summary>
    /// Array pubblico per accesso ai dati di progressione (read-only)
    /// </summary>
    public XPLevelData[] Levels => levels;

    /// <summary>
    /// Livello massimo configurato nella progressione
    /// </summary>
    public int MaxLevel => levels != null && levels.Length > 0 ? levels[levels.Length - 1].level : 0;

    // ===================================
    // PUBLIC METHODS - LEVEL CALCULATION
    // ===================================

    /// <summary>
    /// Calcola il livello corrente in base all'XP totale accumulato
    /// </summary>
    /// <param name="totalXP">Quantità totale di esperienza accumulata</param>
    /// <returns>Livello corrente (minimo 1)</returns>
    /// <remarks>
    /// Utilizza ricerca lineare in array ordinato. Complessità O(n) dove n è il numero di livelli.
    /// </remarks>
    public int GetLevelFromXP(int totalXP)
    {
        // Validazione input di base
        if (totalXP < 0)
        {
            Debug.LogWarning($"⚠️ XP negativo ricevuto: {totalXP}. Utilizzando 0.");
            totalXP = 0;
        }

        int currentLevel = 1;

        // Scorre l'array ordinato fino a trovare il primo livello che richiede più XP di quello disponibile
        foreach (var entry in levels)
        {
            if (totalXP >= entry.totalXPRequired)
                currentLevel = entry.level;
            else
                break;
        }

        return currentLevel;
    }

    /// <summary>
    /// Ottiene l'XP totale necessario per raggiungere il livello successivo
    /// </summary>
    /// <param name="currentLevel">Livello corrente del personaggio</param>
    /// <returns>XP totale richiesto per il prossimo livello, o int.MaxValue se al livello massimo</returns>
    /// <remarks>
    /// Utile per calcolare la progressione e visualizzare la barra XP
    /// </remarks>
    public int GetNextLevelXP(int currentLevel)
    {
        // Se già al livello massimo, ritorna valore sentinella
        if (currentLevel >= MaxLevel)
            return int.MaxValue;

        // Cerca il livello successivo
        foreach (var entry in levels)
        {
            if (entry.level == currentLevel + 1)
                return entry.totalXPRequired;
        }

        return int.MaxValue;
    }

    // ===================================
    // PUBLIC METHODS - PROGRESSION QUERY
    // ===================================

    /// <summary>
    /// Calcola l'XP necessario per avanzare dal livello corrente al prossimo
    /// </summary>
    /// <param name="currentLevel">Livello corrente</param>
    /// <param name="currentXP">XP accumulato nel livello corrente</param>
    /// <returns>XP necessario per il prossimo livello</returns>
    /// <remarks>
    /// Differenza tra XP richiesto per il prossimo livello e quello già accumulato
    /// </remarks>
    public int GetXPToNextLevel(int currentLevel, int currentXP)
    {
        int nextLevelXP = GetNextLevelXP(currentLevel);
        if (nextLevelXP == int.MaxValue)
            return 0;

        int currentLevelXP = GetXPForLevel(currentLevel);
        return Mathf.Max(0, nextLevelXP - currentXP);
    }

    /// <summary>
    /// Ottiene l'XP totale richiesto per un livello specifico
    /// </summary>
    /// <param name="level">Livello da verificare</param>
    /// <returns>XP richiesto per il livello, 0 se livello non valido</returns>
    public int GetXPForLevel(int level)
    {
        foreach (var entry in levels)
        {
            if (entry.level == level)
                return entry.totalXPRequired;
        }

        Debug.LogWarning($"⚠️ Livello {level} non trovato nella progressione XP");
        return 0;
    }

    /// <summary>
    /// Calcola la percentuale di progressione verso il prossimo livello
    /// </summary>
    /// <param name="currentLevel">Livello corrente</param>
    /// <param name="currentXP">XP accumulato</param>
    /// <returns>Percentuale da 0 a 100</returns>
    /// <remarks>
    /// Utile per aggiornare barre di progressione UI
    /// </remarks>
    public float GetProgressPercentage(int currentLevel, int currentXP)
    {
        if (currentLevel >= MaxLevel)
            return 100f;

        int currentLevelXP = GetXPForLevel(currentLevel);
        int nextLevelXP = GetNextLevelXP(currentLevel);

        if (nextLevelXP == int.MaxValue || currentLevelXP >= nextLevelXP)
            return 100f;

        int xpInCurrentLevel = currentXP - currentLevelXP;
        int xpNeededForNextLevel = nextLevelXP - currentLevelXP;

        return Mathf.Clamp01((float)xpInCurrentLevel / xpNeededForNextLevel) * 100f;
    }

    // ===================================
    // VALIDATION METHODS
    // ===================================

    /// <summary>
    /// Valida la correttezza della progressione XP configurata
    /// </summary>
    /// <returns>True se la progressione è valida, False altrimenti</returns>
    /// <remarks>
    /// Verifica che: array non nullo, ordinamento corretto, valori non negativi
    /// </remarks>
    public bool ValidateProgression()
    {
        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("❌ XPProgression: levels array è nullo o vuoto!");
            return false;
        }

        // Verifica che i livelli siano in ordine crescente e gli XP siano crescenti
        for (int i = 0; i < levels.Length; i++)
        {
            if (levels[i].level != i + 1)
            {
                Debug.LogError($"❌ XPProgression: livello {levels[i].level} non in sequenza alla posizione {i}");
                return false;
            }

            if (levels[i].totalXPRequired < 0)
            {
                Debug.LogError($"❌ XPProgression: XP negativo al livello {levels[i].level}");
                return false;
            }

            // Verifica che gli XP siano crescenti (eccetto livello 1 che può essere 0)
            if (i > 0 && levels[i].totalXPRequired <= levels[i - 1].totalXPRequired)
            {
                Debug.LogError($"❌ XPProgression: XP non crescente al livello {levels[i].level}");
                return false;
            }
        }

        Debug.Log($"✅ XPProgression valida: {levels.Length} livelli configurati");
        return true;
    }

    /// <summary>
    /// DEBUG: Stampa la curva di progressione completa nella console
    /// </summary>
    [ContextMenu("Debug Print Progression")]
    public void DebugPrintProgression()
    {
        Debug.Log($"=== XP PROGRESSION CURVE (Max Level: {MaxLevel}) ===");
        foreach (var entry in levels)
        {
            int xpToNext = GetNextLevelXP(entry.level);
            string nextXP = xpToNext == int.MaxValue ? "MAX" : xpToNext.ToString();
            Debug.Log($"Level {entry.level}: {entry.totalXPRequired} XP (Next: {nextXP})");
        }
    }
}