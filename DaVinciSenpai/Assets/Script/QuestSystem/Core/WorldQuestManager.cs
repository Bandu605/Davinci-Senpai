// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Core/WorldQuestManager.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.Collections;

/// <summary>
/// Manager globale per la gestione delle quest basate sul mondo corrente.
/// Coordina il caricamento automatico delle quest appropriate in base alla scena attiva.
/// </summary>
/// <remarks>
/// Questo sistema:
/// 1. Mappa automaticamente le scene ai mondi di gioco
/// 2. Avvia le quest principali del mondo corrente
/// 3. Gestisce le transizioni tra mondi
/// 4. Fornisce debug e tool per sviluppo
/// </remarks>
public class WorldQuestManager : MonoBehaviour
{
    // ===================================
    // SINGLETON PATTERN
    // ===================================

    /// <summary>
    /// Istanza Singleton del WorldQuestManager
    /// </summary>
    public static WorldQuestManager Instance { get; private set; }

    // ===================================
    // SERIALIZED FIELDS - CONFIGURATION
    // ===================================

    [Header("World Scene Configuration")]
    [Tooltip("Mappatura tra mondi, scene e quest corrispondenti")]
    [SerializeField] private List<WorldScene> worldScenes = new List<WorldScene>();

    [Header("Auto-Start Settings")]
    [Tooltip("Se true, inizializza automaticamente al caricamento")]
    [SerializeField] private bool autoInitialize = true;

    [Tooltip("Ritardo prima dell'inizializzazione (per sincronizzazione sistemi)")]
    [SerializeField] private float initializationDelay = 2f;

    [Header("Debug/Test Settings")]
    [Tooltip("Abilita log dettagliati per debugging")]
    [SerializeField] private bool debugMode = true;

    // ===================================
    // PRIVATE FIELDS - STATE
    // ===================================

    private GameWorld currentWorld = GameWorld.Tutorial;
    private string currentSceneName;
    private bool isInitialized = false;

    // ===================================
    // ENUMERATIONS & DATA STRUCTURES
    // ===================================

    /// <summary>
    /// Enumerazione dei mondi di gioco disponibili
    /// </summary>
    public enum GameWorld
    {
        Tutorial,
        HarmonicTowers,
        MonaLisaFragments,
        LabyrinthEscape
    }

    /// <summary>
    /// Struttura dati che mappa un mondo ad una scena e una quest
    /// </summary>
    [System.Serializable]
    public class WorldScene
    {
        [Tooltip("Mondo di gioco")]
        public GameWorld world;

        [Tooltip("Nome della scena Unity")]
        public string sceneName;

        [Tooltip("ID della quest principale del mondo")]
        public string questID;

        [Tooltip("Se true, questa è la quest principale del mondo")]
        public bool isMainQuest = true;
    }

    // ===================================
    // UNITY LIFECYCLE - AWAKE
    // ===================================

    /// <summary>
    /// Inizializzazione Singleton e registrazione eventi
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            Debug.Log("🌍 WorldQuestManager Awake");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ===================================
    // UNITY LIFECYCLE - START
    // ===================================

    /// <summary>
    /// Avvio automatico se configurato
    /// </summary>
    private void Start()
    {
        if (autoInitialize)
        {
            Invoke(nameof(Initialize), initializationDelay);
        }
    }

    // ===================================
    // INITIALIZATION METHODS
    // ===================================

    /// <summary>
    /// Inizializza il manager determinando mondo e scena corrente
    /// </summary>
    private void Initialize()
    {
        if (isInitialized) return;

        currentSceneName = SceneManager.GetActiveScene().name;
        currentWorld = GetWorldForScene(currentSceneName);

        if (debugMode)
        {
            Debug.Log($"🌍 World Quest Manager Initialized");
            Debug.Log($"   Current Scene: {currentSceneName}");
            Debug.Log($"   Current World: {currentWorld}");
        }

        StartCoroutine(InitializeWorldQuest());
        isInitialized = true;
    }

    /// <summary>
    /// Inizializza la quest del mondo corrente in modo asincrono
    /// </summary>
    private IEnumerator InitializeWorldQuest()
    {
        // Attende che QuestManager sia disponibile
        while (QuestManager.Instance == null)
        {
            Debug.Log("⏳ Waiting for QuestManager...");
            yield return new WaitForSeconds(0.5f);
        }

        yield return new WaitForSeconds(1f);
        StartCurrentWorldQuest();
    }

    // ===================================
    // SCENE MANAGEMENT METHODS
    // ===================================

    /// <summary>
    /// Callback chiamato al caricamento di una nuova scena
    /// </summary>
    /// <param name="scene">Scena caricata</param>
    /// <param name="mode">Modalità di caricamento</param>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (debugMode) Debug.Log($"🔄 Scene loaded: {scene.name}");

        string newSceneName = scene.name;
        GameWorld newWorld = GetWorldForScene(newSceneName);

        // Verifica se il mondo o la scena sono cambiati
        if (newWorld != currentWorld || newSceneName != currentSceneName)
        {
            currentSceneName = newSceneName;
            currentWorld = newWorld;

            if (debugMode)
            {
                Debug.Log($"🌍 World Changed: {currentWorld} (Scene: {currentSceneName})");
            }

            StartCoroutine(InitializeWorldQuest());
        }
    }

    /// <summary>
    /// Determina il mondo di gioco per una data scena
    /// </summary>
    /// <param name="sceneName">Nome della scena Unity</param>
    /// <returns>Mondo di gioco corrispondente</returns>
    private GameWorld GetWorldForScene(string sceneName)
    {
        // Cerca corrispondenza esatta nella configurazione
        var worldScene = worldScenes.FirstOrDefault(ws => ws.sceneName == sceneName);
        if (worldScene != null)
        {
            return worldScene.world;
        }

        // Fallback: mappatura basata su nomi delle scene
        string lowerSceneName = sceneName.ToLower();

        if (lowerSceneName.Contains("tutorial")) return GameWorld.Tutorial;
        if (lowerSceneName.Contains("dark") || lowerSceneName.Contains("harmonic")) return GameWorld.HarmonicTowers;
        if (lowerSceneName.Contains("mona") || lowerSceneName.Contains("lisa")) return GameWorld.MonaLisaFragments;
        if (lowerSceneName.Contains("labyrinth") || lowerSceneName.Contains("rac")) return GameWorld.LabyrinthEscape;

        if (debugMode) Debug.LogWarning($"⚠️ Scene {sceneName} not mapped to any world, defaulting to Tutorial");
        return GameWorld.Tutorial;
    }

    // ===================================
    // QUEST STARTING METHODS
    // ===================================

    /// <summary>
    /// Avvia la quest principale del mondo corrente
    /// </summary>
    private void StartCurrentWorldQuest()
    {
        var worldQuest = GetQuestForWorld(currentWorld);
        if (worldQuest != null && QuestManager.Instance != null)
        {
            string questID = worldQuest.questID;

            if (debugMode)
            {
                Debug.Log($"🎯 Attempting to start quest: {questID} for world: {currentWorld}");
            }

            // Controlla se la quest è già attiva o completata
            if (QuestManager.Instance.IsQuestActive(questID))
            {
                if (debugMode) Debug.Log($"ℹ️ Quest {questID} is already active - skipping start");
                return;
            }

            if (QuestManager.Instance.IsQuestCompleted(questID))
            {
                if (debugMode) Debug.Log($"ℹ️ Quest {questID} is already completed - skipping start");
                return;
            }

            StartCoroutine(StartQuestWhenReady(questID));
        }
        else
        {
            Debug.LogError($"❌ No quest configured for world: {currentWorld}");
        }
    }

    /// <summary>
    /// Avvia una quest quando il componente è pronto
    /// </summary>
    /// <param name="questID">ID della quest da avviare</param>
    private IEnumerator StartQuestWhenReady(string questID)
    {
        MonoBehaviour questComponent = null;
        float timeout = 5f;
        float elapsed = 0f;

        if (debugMode) Debug.Log($"🔍 Looking for quest component: {questID}");

        // Cerca il componente della quest con timeout
        while (questComponent == null && elapsed < timeout)
        {
            questComponent = FindQuestComponent(questID);
            if (questComponent == null)
            {
                yield return new WaitForSeconds(0.2f);
                elapsed += 0.2f;
            }
        }

        if (questComponent != null)
        {
            // Attende breve periodo per stabilizzazione
            yield return new WaitForSeconds(0.5f);

            // Prova a chiamare il metodo specifico della quest
            string methodName = "Start" + GetQuestClassName(questID) + "Quest";
            var method = questComponent.GetType().GetMethod(methodName);

            if (method != null)
            {
                method.Invoke(questComponent, null);
                if (debugMode) Debug.Log($"✅ Started quest via method: {methodName}");
            }
            else
            {
                // Fallback al metodo generico StartQuest
                var genericMethod = questComponent.GetType().GetMethod("StartQuest");
                if (genericMethod != null)
                {
                    genericMethod.Invoke(questComponent, null);
                    if (debugMode) Debug.Log($"✅ Started quest via generic StartQuest() method");
                }
                else
                {
                    Debug.LogError($"❌ Method {methodName} or StartQuest() not found on {questComponent.GetType().Name}");
                }
            }
        }
        else
        {
            Debug.LogError($"❌ Quest component not found after timeout: {questID}");
        }
    }

    // ===================================
    // QUEST COMPONENT DISCOVERY
    // ===================================

    /// <summary>
    /// Trova il componente MonoBehaviour associato a una quest
    /// </summary>
    /// <param name="questID">ID della quest da cercare</param>
    /// <returns>Componente MonoBehaviour o null se non trovato</returns>
    private MonoBehaviour FindQuestComponent(string questID)
    {
        // Ricerca per ID nota
        switch (questID)
        {
            case "tutorial_quest":
                return FindObjectOfType<TutorialQuest>();
            case "harmonic_towers":
                return FindObjectOfType<HarmonicTowersQuest>();
            case "mona_lisa_fragments":
                return FindObjectOfType<MonaLisaFragmentsQuest>();
            case "labyrinth_escape":
                return FindObjectOfType<LabyrinthQuest>();
            default:
                // Ricerca generica di qualsiasi componente con metodo StartQuest
                var allMonoBehaviours = FindObjectsOfType<MonoBehaviour>();
                foreach (var mb in allMonoBehaviours)
                {
                    var method = mb.GetType().GetMethod("StartQuest");
                    if (method != null)
                    {
                        if (debugMode) Debug.Log($"🔍 Found component with StartQuest(): {mb.GetType().Name}");
                        return mb;
                    }
                }
                return null;
        }
    }

    /// <summary>
    /// Converte un ID quest in un nome di classe
    /// </summary>
    /// <param name="questID">ID della quest</param>
    /// <returns>Nome della classe in formato PascalCase</returns>
    private string GetQuestClassName(string questID)
    {
        switch (questID)
        {
            case "tutorial_quest": return "Tutorial";
            case "harmonic_towers": return "HarmonicTowers";
            case "mona_lisa_fragments": return "MonaLisa";
            case "labyrinth_escape": return "Labyrinth";
            default: return questID.Replace("_", "");
        }
    }

    // ===================================
    // PUBLIC METHODS - WORLD MANAGEMENT
    // ===================================

    /// <summary>
    /// Ottiene la quest configurata per un mondo specifico
    /// </summary>
    /// <param name="world">Mondo di gioco</param>
    /// <returns>Configurazione WorldScene o null se non trovata</returns>
    private WorldScene GetQuestForWorld(GameWorld world)
    {
        return worldScenes.FirstOrDefault(ws => ws.world == world && ws.isMainQuest);
    }

    /// <summary>
    /// Restituisce il mondo di gioco corrente
    /// </summary>
    /// <returns>Enumerazione GameWorld corrente</returns>
    public GameWorld GetCurrentWorld() => currentWorld;

    /// <summary>
    /// Restituisce il nome della scena corrente
    /// </summary>
    /// <returns>Nome della scena Unity</returns>
    public string GetCurrentSceneName() => currentSceneName;

    /// <summary>
    /// Verifica se una quest è la quest principale del mondo corrente
    /// </summary>
    /// <param name="questID">ID della quest da verificare</param>
    /// <returns>True se è la quest principale del mondo corrente</returns>
    public bool IsCurrentWorldQuest(string questID)
    {
        var currentWorldQuest = GetQuestForWorld(currentWorld);
        return currentWorldQuest != null && currentWorldQuest.questID == questID;
    }

    /// <summary>
    /// Avanza al prossimo mondo di gioco
    /// </summary>
    /// <remarks>
    /// Carica la scena configurata per il mondo successivo
    /// </remarks>
    public void AdvanceToNextWorld()
    {
        GameWorld nextWorld = GetNextWorld(currentWorld);
        var nextWorldScene = worldScenes.FirstOrDefault(ws => ws.world == nextWorld);

        if (nextWorldScene != null && !string.IsNullOrEmpty(nextWorldScene.sceneName))
        {
            if (debugMode) Debug.Log($"🌍 Advancing to next world: {nextWorld} (Scene: {nextWorldScene.sceneName})");

            // ✅ FIX: usa la schermata di caricamento se presente (evita il flash del mondo precedente)
            LoadSceneWithOptionalLoading(nextWorldScene.sceneName);
        }
        else
        {
            Debug.LogError($"❌ No scene configured for next world: {nextWorld}");
        }
    }

    /// <summary>
    /// Carica una scena usando LoadingScreenUI se disponibile, altrimenti SceneManager.LoadScene.
    /// </summary>
    private void LoadSceneWithOptionalLoading(string sceneName)
    {
        // NOTA: LoadingScreenUI deve essere un singleton (di solito DontDestroyOnLoad).
        // Se non esiste in scena in quel momento, facciamo fallback sul load normale.
        if (LoadingScreenUI.Instance != null)
        {
            if (debugMode) Debug.Log("🟦 LoadingScreenUI найден -> LoadSceneWithLoading");
            LoadingScreenUI.Instance.LoadSceneWithLoading(sceneName);
        }
        else
        {
            Debug.LogWarning("🟨 LoadingScreenUI non trovato -> SceneManager.LoadScene");
            SceneManager.LoadScene(sceneName);
        }
    }

    /// <summary>
    /// Determina il prossimo mondo nella progressione
    /// </summary>
    /// <param name="current">Mondo corrente</param>
    /// <returns>Mondo successivo nella progressione</returns>
    private GameWorld GetNextWorld(GameWorld current)
    {
        return current switch
        {
            GameWorld.Tutorial => GameWorld.HarmonicTowers,
            GameWorld.HarmonicTowers => GameWorld.MonaLisaFragments,
            GameWorld.MonaLisaFragments => GameWorld.LabyrinthEscape,
            GameWorld.LabyrinthEscape => GameWorld.LabyrinthEscape, // Fine del gioco
            _ => GameWorld.Tutorial
        };
    }

    // ===================================
    // DEBUG METHODS
    // ===================================

    /// <summary>
    /// Stampa lo stato corrente del manager nella console
    /// </summary>
    [ContextMenu("Print World State")]
    public void DebugWorldState()
    {
        Debug.Log("=== 🌍 WORLD QUEST MANAGER STATE ===");
        Debug.Log($"Current Scene: {currentSceneName}");
        Debug.Log($"Current World: {currentWorld}");

        var currentQuest = GetQuestForWorld(currentWorld);
        if (currentQuest != null)
        {
            Debug.Log($"Current World Quest: {currentQuest.questID}");
            if (QuestManager.Instance != null)
            {
                string status = QuestManager.Instance.IsQuestActive(currentQuest.questID) ? "ACTIVE" :
                              QuestManager.Instance.IsQuestCompleted(currentQuest.questID) ? "COMPLETED" : "NOT STARTED";
                Debug.Log($"Quest Status: {status}");
            }
        }

        Debug.Log("Configured World Scenes:");
        foreach (var worldScene in worldScenes)
        {
            Debug.Log($"  - {worldScene.world}: {worldScene.sceneName} -> {worldScene.questID} {(worldScene.isMainQuest ? "(MAIN)" : "")}");
        }
    }

    /// <summary>
    /// Forza l'avvio della quest del mondo corrente
    /// </summary>
    [ContextMenu("Force Start Current Quest")]
    public void DebugForceStartCurrent()
    {
        StartCurrentWorldQuest();
    }

    // ===================================
    // UNITY LIFECYCLE - ONDESTROY
    // ===================================

    /// <summary>
    /// Pulizia alla distruzione del componente
    /// </summary>
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}
