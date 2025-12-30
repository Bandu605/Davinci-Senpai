// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/TutorialQuest.cs
// Version: betha 1.1.1
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Gestisce la quest Tutorial divisa in 3 fasi:
/// Fase 1: movimento base (WASD, salto, crouch, toggle camera, corsa)
/// Fase 2: interazione/UI (prendi chiave, apri chest, inventario, equip/unequip)
/// Fase 3: finale (parla con Vitruvian Man) -> completa tutorial e passa al mondo successivo
///
/// Supporta resume da salvataggio (loadingFromSave) evitando respawn duplicati degli oggetti.
///
/// PATCH (richiesta Lorenzo):
/// - Il primo dialogo col Vitruviano NON manda più subito al DarkWorld.
/// - Ora: avvia una battle additiva in BattleArena (TemporarySceneManager.StartBattle)
/// - A fine battle (WIN): BattleEndState + BattlePostActionRouter portano al DarkWorld.
/// </summary>
public class TutorialQuest : MonoBehaviour
{
    [Header("Tutorial Configuration")]
    [SerializeField] private GameObject vitruvianManPrefab;     // Prefab del Vitruvian Man (fase 3); se null usa fallback
    [SerializeField] private bool autoStartOnAwake = true;       // Se true avvia automaticamente la quest quando parte la scena

    [Header("Music Configuration")]
    [SerializeField] private AudioClip tutorialBackgroundMusic;  // Traccia musicale del tutorial
    [SerializeField] private float musicVolume = 1.0f;           // (Non usato qui) Moltiplicatore volume musica

    [Header("Audio Settings")]
    [SerializeField] private AudioClip questStartSound;          // SFX all'avvio quest
    [SerializeField] private AudioClip phaseCompleteSound;       // SFX completamento fase
    [SerializeField] private AudioClip questCompleteSound;       // SFX completamento quest
    [SerializeField] private float questVolume = 1.0f;           // Volume base per SFX della quest

    [Header("Chest Configuration")]
    [SerializeField] private GameObject lockedChestPrefab;       // Prefab della chest bloccata (richiede chiave)
    [SerializeField] private GameObject unlockedChestPrefab;     // Prefab della chest già sbloccata
    [SerializeField] private GameObject keyItemPrefab;           // Prefab chiave (Rusty Key) da raccogliere

    // ✅ PATCH: Vitruvian -> Battle
    [Header("Vitruvian -> Battle (NEW)")]
    [SerializeField] private List<EnemyCharacter> vitruvianBattleEnemies = new List<EnemyCharacter>();
    [SerializeField] private float startBattleDelaySeconds = 1.0f;

    // (OPZIONALE ma consigliato) per riconoscere la chiave anche se cambia il nome item
    [SerializeField] private int rustyKeyItemID = -1; // se >=0, matcha anche su itemID

    [Header("Spawn Positions")]
    // Posizioni hardcoded per spawn oggetti del tutorial (fase 2 e fase 3)
    private readonly Vector3 CHEST_LOCKED_POS = new Vector3(20f, -39f, 20f);
    private readonly Vector3 CHEST_UNLOCKED_POS = new Vector3(-20f, -39f, -20f);
    private readonly Vector3 KEY_POS = new Vector3(0f, -39f, 0f);
    private readonly Vector3 VITRUVIAN_POS = new Vector3(0f, -39f, 0f);

    // Reference alla quest registrata nel QuestManager
    private Quest tutorialQuest;

    // Riferimenti ai sistemi di gioco per monitorare input e stato movimento
    private MovementSystem movementSystem;
    private InputSystem inputSystem;
    private CameraSystem cameraSystem;

    // Flag fase 1 (movimento)
    private bool hasMoved = false;
    private bool hasJumped = false;
    private bool hasCrouched = false;
    private bool hasToggledView = false;
    private bool hasRun = false;

    // Flag fase 2 (interazione/UI)
    private bool hasPickedUpKey = false;
    private bool hasOpenedLockedChest = false;
    private bool hasOpenedUnlockedChest = false;
    private bool hasOpenedInventory = false;
    private bool hasEquippedItem = false;
    private bool hasUnequippedItem = false;

    // Oggetti spawnati runtime (fase 2)
    private GameObject spawnedLockedChest;
    private GameObject spawnedUnlockedChest;
    private GameObject spawnedKey;

    // Struttura opzionale per tracking chest (in questo script è presente ma poco usata)
    private List<TutorialChestTracker> chestTrackers = new List<TutorialChestTracker>();

    // Coroutine che controlla il completamento della fase 1
    private Coroutine monitorPhase1Coroutine;

    // Stato quest
    private bool questStarted = false;           // Evita doppi start
    private bool loadingFromSave = false;        // ⭐ Flag: true quando stai riprendendo da un salvataggio

    /// <summary>
    /// Tracker semplice per ricordare stato chest.
    /// (Utile se vuoi estendere debug o tracking manuale senza affidarti solo agli eventi.)
    /// </summary>
    [System.Serializable]
    public class TutorialChestTracker
    {
        public GameObject chestObject;           // GameObject della chest
        public bool isLocked;                    // True se chest bloccata
        public bool wasOpened;                   // True se chest aperta (tracking interno)
        public float lastInteractionTime;        // Ultimo timestamp interazione (debug/anti-spam)

        public TutorialChestTracker(GameObject chest, bool locked)
        {
            chestObject = chest;
            isLocked = locked;
            wasOpened = false;
            lastInteractionTime = 0f;
        }
    }

    /// <summary>
    /// Entry point: avvia la routine di init (attende QuestManager/AudioManager, registra quest e start/resume).
    /// </summary>
    private void Start()
    {
        StartCoroutine(InitializeAndStartQuest());
    }

    /// <summary>
    /// Ogni frame: se la quest è attiva e fase 1 non è completa, monitora input/stato.
    /// </summary>
    private void Update()
    {
        if (tutorialQuest != null && tutorialQuest.status == QuestStatus.Active && !AllPhase1Completed())
        {
            MonitorPhase1Input();
        }
    }

    /// <summary>
    /// Inizializzazione robusta:
    /// - attende QuestManager
    /// - inizializza AudioManager
    /// - registra quest
    /// - se autoStart: avvia quest o riprende da save
    /// </summary>
    private IEnumerator InitializeAndStartQuest()
    {
        // Attendi che il QuestManager sia pronto (ordine di init scene-safe)
        while (QuestManager.Instance == null)
        {
            yield return new WaitForSeconds(0.1f);
        }

        // Connessione AudioManager (e rimozione eventuale AudioSource locale)
        yield return StartCoroutine(InitializeAudioManager());
        yield return new WaitForSeconds(0.2f);

        // Registra quest (o recupera quella già attiva)
        RegisterQuest();
        yield return new WaitForSeconds(0.1f);

        // Avvio automatico, se abilitato
        if (autoStartOnAwake && !questStarted)
        {
            // Se la quest non è attiva, prova ad avviarla
            if (!QuestManager.Instance.IsQuestActive("tutorial_quest"))
            {
                bool started = QuestManager.Instance.StartQuest("tutorial_quest");
                if (started)
                {
                    Debug.Log("🎓 Tutorial quest started automatically!");
                    questStarted = true;

                    // Piccola attesa per lasciare al sistema di quest/HUD di aggiornarsi
                    yield return new WaitForSeconds(0.2f);

                    // Start della logica tutorial vera e propria
                    StartTutorialQuest();
                }
                else
                {
                    Debug.LogError("❌ Failed to start tutorial quest!");
                }
            }
            else
            {
                // Quest già attiva: tipicamente avvio da save
                Debug.Log("ℹ️ Tutorial quest already active from save");
                questStarted = true;
                ResumeQuestFromSave();
            }
        }
    }

    /// <summary>
    /// Attende l'AudioManager e rimuove eventuali AudioSource locali per evitare doppio audio.
    /// </summary>
    private IEnumerator InitializeAudioManager()
    {
        Debug.Log("🎵 Initializing AudioManager connection for Tutorial...");
        float timeout = 5f;
        float timer = 0f;

        // Attendi AudioManager.instance (con timeout)
        while (AudioManager.instance == null && timer < timeout)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (AudioManager.instance == null)
        {
            Debug.LogError("❌ AudioManager.instance not found after timeout!");
            yield break;
        }

        Debug.Log($"✅ AudioManager connected: {AudioManager.instance.gameObject.name}");

        // Difensivo: se questo GO ha un AudioSource, lo rimuoviamo per centralizzare l'audio su AudioManager
        AudioSource localSource = GetComponent<AudioSource>();
        if (localSource != null)
        {
            Debug.LogError("❌ TROVATO AudioSource LOCALE su TutorialQuest - RIMUOVO!");
            DestroyImmediate(localSource);
        }
    }

    /// <summary>
    /// Riproduce la musica del tutorial (immediata, senza fade).
    /// Evita di riavviare la stessa clip se è già in riproduzione.
    /// </summary>
    private void PlayTutorialMusic()
    {
        if (tutorialBackgroundMusic == null)
        {
            Debug.LogError("❌ tutorialBackgroundMusic non assegnato!");
            return;
        }

        if (AudioManager.instance != null)
        {
            // Skip se già in play lo stesso brano
            if (AudioManager.instance.musicSource != null &&
                AudioManager.instance.musicSource.clip == tutorialBackgroundMusic &&
                AudioManager.instance.musicSource.isPlaying)
            {
                Debug.Log($"🎵 Tutorial music {tutorialBackgroundMusic.name} already playing");
                return;
            }

            Debug.Log($"🎵 Playing tutorial background music: {tutorialBackgroundMusic.name}");

            // Nota: qui usi PlayMusicImmediate (niente fade), coerente col tutorial
            AudioManager.instance.PlayMusicImmediate(tutorialBackgroundMusic);
        }
        else
        {
            Debug.LogError("❌ AudioManager.instance not found! Cannot play tutorial music.");
        }
    }

    /// <summary>
    /// Helper SFX: se clip non assegnata, usa fallback string (SFX key) nell'AudioManager.
    /// </summary>
    private void PlayQuestSound(AudioClip specificClip, string fallbackSound)
    {
        if (specificClip != null)
        {
            AudioManager.instance.PlaySFX(specificClip, questVolume);
            Debug.Log($"🔊 Playing quest sound: {specificClip.name}");
        }
        else if (!string.IsNullOrEmpty(fallbackSound))
        {
            AudioManager.instance.PlaySFX(fallbackSound);
            Debug.Log($"🔊 Playing fallback quest sound: {fallbackSound}");
        }
    }

    /// <summary>
    /// SFX per completamento fase (clip dedicata o fallback "phase_complete").
    /// </summary>
    private void PlayPhaseCompleteSound()
    {
        if (phaseCompleteSound != null)
        {
            AudioManager.instance.PlaySFX(phaseCompleteSound, questVolume);
            Debug.Log($"🔊 Playing phase complete sound: {phaseCompleteSound.name}");
        }
        else
        {
            AudioManager.instance.PlaySFX("phase_complete");
            Debug.Log($"🔊 Playing fallback phase complete sound");
        }
    }

    /// <summary>
    /// SFX per completamento quest (clip dedicata o fallback "quest_complete").
    /// </summary>
    private void PlayQuestCompleteSound()
    {
        if (questCompleteSound != null)
        {
            AudioManager.instance.PlaySFX(questCompleteSound, questVolume * 1.2f);
            Debug.Log($"🔊 Playing quest complete sound: {questCompleteSound.name}");
        }
        else
        {
            AudioManager.instance.PlaySFX("quest_complete");
            Debug.Log($"🔊 Playing fallback quest complete sound");
        }
    }

    /// <summary>
    /// Registra la quest nel QuestManager se non esiste/attiva.
    /// Se già attiva, recupera l'istanza e (ri)lega eventi.
    /// </summary>
    private void RegisterQuest()
    {
        // Se la quest è già attiva (tipicamente load), non la ricreare
        if (QuestManager.Instance != null && QuestManager.Instance.IsQuestActive("tutorial_quest"))
        {
            Debug.Log("ℹ️ Tutorial quest already active - skipping registration");
            tutorialQuest = QuestManager.Instance.GetActiveQuest("tutorial_quest");
            if (tutorialQuest != null)
            {
                SetupQuestEvents();
            }
            return;
        }

        // Costruzione definizione quest + obiettivi
        tutorialQuest = new Quest
        {
            questID = "tutorial_quest",
            questName = "Welcome to the World of Ink",
            questDescription = "Learn the basic controls and mechanics of the game.",
            questType = QuestType.Tutorial,
            objectives = new List<QuestObjective>
            {
                // Fase 1: controlli movimento base (attivi subito)
                new QuestObjective { objectiveID = "move_wasd", description = "Move with WASD", type = ObjectiveType.Simple, targetProgress = 1, isActive = true },
                new QuestObjective { objectiveID = "jump_space", description = "Jump with Spacebar", type = ObjectiveType.Simple, targetProgress = 1, isActive = true },
                new QuestObjective { objectiveID = "crouch_c", description = "Crouch with C", type = ObjectiveType.Simple, targetProgress = 1, isActive = true },
                new QuestObjective { objectiveID = "toggle_view", description = "Change camera view with ALT", type = ObjectiveType.Simple, targetProgress = 1, isActive = true },
                new QuestObjective { objectiveID = "run_shift", description = "Run with Shift+Movement", type = ObjectiveType.Simple, targetProgress = 1, isActive = true },

                // Fase 2: interazione + UI (inizialmente disattivi)
                new QuestObjective { objectiveID = "pickup_key", description = "Pick up the Rusty Key with E", type = ObjectiveType.Simple, targetProgress = 1, isActive = false },
                new QuestObjective { objectiveID = "open_locked_chest", description = "Open the locked chest with E", type = ObjectiveType.Simple, targetProgress = 1, isActive = false },
                new QuestObjective { objectiveID = "open_unlocked_chest", description = "Open the unlocked chest with E", type = ObjectiveType.Simple, targetProgress = 1, isActive = false },
                new QuestObjective { objectiveID = "open_inventory", description = "Open Inventory with I", type = ObjectiveType.Simple, targetProgress = 1, isActive = false },
                new QuestObjective { objectiveID = "equip_item", description = "Equip an item from inventory", type = ObjectiveType.Simple, targetProgress = 1, isActive = false },
                new QuestObjective { objectiveID = "unequip_item", description = "Unequip an item", type = ObjectiveType.Simple, targetProgress = 1, isActive = false },

                // Fase 3: finale
                new QuestObjective { objectiveID = "talk_vitruvian", description = "Talk to the Vitruvian Man", type = ObjectiveType.Simple, targetProgress = 1, isActive = false }
            }
        };

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.RegisterQuest(tutorialQuest);
            SetupQuestEvents();
            Debug.Log("✅ TutorialQuest registered successfully");
        }
        else
        {
            Debug.LogError("❌ QuestManager not found during TutorialQuest registration!");
            Invoke(nameof(RegisterQuest), 0.5f);
        }

        // Listener eventi chest (fase 2)
        SubscribeToChestEvents();
    }

    /// <summary>
    /// Collega l'evento globale di completamento obiettivi (debug/log).
    /// </summary>
    private void SetupQuestEvents()
    {
        QuestManager.Instance.OnObjectiveCompleted += OnTutorialObjectiveCompleted;
    }

    /// <summary>
    /// ✅ FLAG HELPER: esclude oggetti spawnati dalla quest dal world-save (se SaveableEntity supporta la feature).
    /// </summary>
    private void MarkAsQuestSpawnedNoWorldSave(GameObject go)
    {
        if (go == null) return;
        var saveable = go.GetComponent<SaveableEntity>();
        if (saveable != null)
        {
            saveable.SetSaveInWorldState(false);
        }
    }

    /// <summary>
    /// Chiamata tipica post-load: ripristina flags, riattiva listener, evita respawn duplicati.
    /// </summary>
    public void ReactivateAfterLoad(bool fromSave = false)
    {
        Debug.Log($"🔄 TutorialQuest: ReactivateAfterLoad chiamato (fromSave: {fromSave})");
        loadingFromSave = fromSave;

        tutorialQuest = QuestManager.Instance.GetActiveQuest("tutorial_quest");
        if (tutorialQuest != null && tutorialQuest.status == QuestStatus.Active)
        {
            Debug.Log("🔄 Ripristino stato tutorial...");
            RestoreObjectiveStates();
            ReactivateAllEventListeners();
            PlayTutorialMusic();

            // Su load, prova a recuperare oggetti già presenti (se il tuo save li reinstanzia)
            if (loadingFromSave)
            {
                CheckAndSkipExistingObjects();
            }

            // Riprendi dalla fase corretta in base ai flag
            if (AllPhase1Completed() && !AllPhase2Completed())
            {
                Debug.Log("🔄 Riprendo dalla Fase 2");
                StartPhase2Interaction();
            }
            else if (AllPhase2Completed())
            {
                Debug.Log("🔄 Riprendo dalla Fase 3");
                StartPhase3Finale();
            }
            else
            {
                Debug.Log("🔄 Riprendo dalla Fase 1");
                monitorPhase1Coroutine = StartCoroutine(MonitorPhase1Completion());
            }

            Debug.Log("✅ TutorialQuest riattivata");
        }
    }

    /// <summary>
    /// Cerca in scena per nome oggetti tutorial già esistenti e li assegna ai riferimenti,
    /// così eviti di respawnarli in duplicato dopo un load.
    /// </summary>
    private void CheckAndSkipExistingObjects()
    {
        Debug.Log("🔍 [TUTORIAL] Verifico oggetti già presenti nella scena...");

        GameObject existingLockedChest = GameObject.Find("LockedChest_Tutorial");
        if (existingLockedChest != null)
        {
            spawnedLockedChest = existingLockedChest;
            Debug.Log("✅ Chest bloccata già presente - non respawnata");
        }

        GameObject existingUnlockedChest = GameObject.Find("UnlockedChest_Tutorial");
        if (existingUnlockedChest != null)
        {
            spawnedUnlockedChest = existingUnlockedChest;
            Debug.Log("✅ Chest sbloccata già presente - non respawnata");
        }

        GameObject existingKey = GameObject.Find("RustyKey_Tutorial");
        if (existingKey != null)
        {
            spawnedKey = existingKey;
            Debug.Log("✅ Chiave già presente - non respawnata");
        }

        GameObject existingVitruvian = GameObject.Find("Vitruvian_Man_Tutorial");
        if (existingVitruvian != null)
        {
            Debug.Log("✅ Vitruvian Man già presente");
        }
    }

    /// <summary>
    /// Ripristina i flag booleani leggendo lo stato degli obiettivi salvati nella quest.
    /// </summary>
    private void RestoreObjectiveStates()
    {
        if (tutorialQuest == null) return;

        foreach (var objective in tutorialQuest.objectives)
        {
            switch (objective.objectiveID)
            {
                // Fase 1
                case "move_wasd": hasMoved = objective.IsCompleted; break;
                case "jump_space": hasJumped = objective.IsCompleted; break;
                case "crouch_c": hasCrouched = objective.IsCompleted; break;
                case "toggle_view": hasToggledView = objective.IsCompleted; break;
                case "run_shift": hasRun = objective.IsCompleted; break;

                // Fase 2
                case "pickup_key": hasPickedUpKey = objective.IsCompleted; break;
                case "open_locked_chest": hasOpenedLockedChest = objective.IsCompleted; break;
                case "open_unlocked_chest": hasOpenedUnlockedChest = objective.IsCompleted; break;
                case "open_inventory": hasOpenedInventory = objective.IsCompleted; break;
                case "equip_item": hasEquippedItem = objective.IsCompleted; break;
                case "unequip_item": hasUnequippedItem = objective.IsCompleted; break;
            }
        }

        Debug.Log($"📊 Stato obiettivi ripristinato: Moved={hasMoved}, Jumped={hasJumped}, etc.");
    }

    /// <summary>
    /// Riattiva/ri-collega tutti i listener necessari (QuestManager, Inventory, ChestEvents, Dialogue).
    /// </summary>
    private void ReactivateAllEventListeners()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnObjectiveCompleted += OnTutorialObjectiveCompleted;
        }

        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.OnItemAdded += OnItemPickedUp;
        }

        SubscribeToChestEvents();

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded += OnVitruvianDialogueEnded;
        }

        Debug.Log("🔗 Tutti gli eventi riattivati");
    }

    /// <summary>
    /// Resume “classico” se la quest risulta già attiva:
    /// - ripristina stati
    /// - riattiva listener
    /// - recupera oggetti esistenti
    /// - riprende dalla fase corretta
    /// </summary>
    private void ResumeQuestFromSave()
    {
        Debug.Log("📋 Resuming tutorial from saved state...");
        loadingFromSave = true;

        tutorialQuest = QuestManager.Instance.GetActiveQuest("tutorial_quest");
        if (tutorialQuest == null)
        {
            Debug.LogError("❌ Cannot resume: tutorial quest not found!");
            return;
        }

        PlayTutorialMusic();
        RestoreObjectiveStates();
        ReactivateAllEventListeners();
        CheckAndSkipExistingObjects();

        if (AllPhase1Completed() && !AllPhase2Completed())
        {
            Debug.Log("📋 Resuming Phase 2 from saved state");
            StartPhase2Interaction();
        }
        else if (AllPhase2Completed())
        {
            Debug.Log("📋 Resuming Phase 3 from saved state");
            StartPhase3Finale();
        }
        else
        {
            Debug.Log("📋 Resuming Phase 1 from saved state");
            StartTutorialQuest();
        }
    }

    /// <summary>
    /// Start logica tutorial (Fase 1):
    /// - musica + sfx start
    /// - trova sistemi (movement/input/camera)
    /// - avvia coroutine che attende completamento fase 1
    /// </summary>
    public void StartTutorialQuest()
    {
        Debug.Log("🎓 Tutorial started - Phase 1: Movement");
        PlayTutorialMusic();
        PlayQuestSound(questStartSound, "quest_start");

        // Recupera i sistemi necessari
        movementSystem = FindObjectOfType<MovementSystem>();
        inputSystem = FindObjectOfType<InputSystem>();
        cameraSystem = FindObjectOfType<CameraSystem>();

        if (movementSystem == null)
        {
            Debug.LogWarning("⚠️ MovementSystem not found! Tutorial input monitoring may not work.");
        }
        if (inputSystem == null)
        {
            Debug.LogWarning("⚠️ InputSystem not found! Tutorial input monitoring may not work.");
        }

        // Avvia controllo completamento fase 1
        monitorPhase1Coroutine = StartCoroutine(MonitorPhase1Completion());
    }

    /// <summary>
    /// Controlla i requisiti della fase 1 e aggiorna i rispettivi obiettivi nel QuestManager.
    /// </summary>
    private void MonitorPhase1Input()
    {
        if (movementSystem == null) return;

        // Movimento (WASD)
        if (!hasMoved && movementSystem.IsMoving)
        {
            hasMoved = true;
            QuestManager.Instance?.UpdateObjective("tutorial_quest", "move_wasd");
            Debug.Log("✅ Learned: Movement (WASD)");
        }

        // Salto (Space)
        if (!hasJumped && inputSystem != null && inputSystem.GetJumpKeyDown())
        {
            hasJumped = true;
            QuestManager.Instance?.UpdateObjective("tutorial_quest", "jump_space");
            Debug.Log("✅ Learned: Jump (Spacebar)");
        }

        // Crouch (C)
        if (!hasCrouched && inputSystem != null && inputSystem.GetCrouchKeyDown())
        {
            hasCrouched = true;
            QuestManager.Instance?.UpdateObjective("tutorial_quest", "crouch_c");
            Debug.Log("✅ Learned: Crouch (C)");
        }

        // Toggle camera (ALT) - qui usi Input diretto
        if (!hasToggledView && Input.GetKeyDown(KeyCode.LeftAlt))
        {
            hasToggledView = true;
            QuestManager.Instance?.UpdateObjective("tutorial_quest", "toggle_view");
            Debug.Log("✅ Learned: Camera Toggle (ALT)");
        }

        // Corsa (Shift + movimento) - dipende dal MovementSystem
        if (!hasRun && movementSystem.IsRunning)
        {
            hasRun = true;
            QuestManager.Instance?.UpdateObjective("tutorial_quest", "run_shift");
            Debug.Log("✅ Learned: Run (Shift+Movement)");
        }
    }

    /// <summary>
    /// Coroutine: aspetta finché la fase 1 non risulta completata.
    /// Poi suona SFX e avvia fase 2.
    /// </summary>
    private IEnumerator MonitorPhase1Completion()
    {
        Debug.Log("📋 Monitoring Phase 1: Completion Check");
        while (!AllPhase1Completed())
        {
            yield return new WaitForSeconds(0.1f);
        }

        // Se c'è una coroutine registrata, fermala (difensivo)
        if (monitorPhase1Coroutine != null) StopCoroutine(monitorPhase1Coroutine);

        PlayPhaseCompleteSound();
        Debug.Log("🎉 Phase 1 completed! Starting Phase 2...");
        StartPhase2Interaction();
    }

    /// <summary>
    /// True se tutti i requisiti della fase 1 sono completati.
    /// </summary>
    private bool AllPhase1Completed()
    {
        return hasMoved && hasJumped && hasCrouched && hasToggledView && hasRun;
    }

    /// <summary>
    /// Avvia Fase 2:
    /// - spawna oggetti interazione (chest/chiave) se necessario
    /// - attiva gli obiettivi fase 2
    /// - avvia coroutine di monitor fase 2 (inventario/equip)
    /// </summary>
    private void StartPhase2Interaction()
    {
        Debug.Log("📋 Starting Phase 2: Interaction & UI");

        // Spawn oggetti (ma non salvarli nel world state)
        if (!loadingFromSave || spawnedLockedChest == null) SpawnLockedChest();
        if (!loadingFromSave || spawnedUnlockedChest == null) SpawnUnlockedChest();
        if (!loadingFromSave || spawnedKey == null) SpawnKey();

        // (Ri)sottoscrivi eventi chest (open/unlock)
        SubscribeToChestEvents();

        // Attiva obiettivi fase 2 nell'HUD/quest
        ActivateObjective("pickup_key");
        ActivateObjective("open_locked_chest");
        ActivateObjective("open_unlocked_chest");
        ActivateObjective("open_inventory");
        ActivateObjective("equip_item");
        ActivateObjective("unequip_item");

        // Avvia monitoraggio interazioni inventario/equip
        StartCoroutine(MonitorPhase2Interaction());
    }

    /// <summary>
    /// Spawna chest bloccata e la configura (via reflection) con ID e quest associata.
    /// </summary>
    private void SpawnLockedChest()
    {
        if (spawnedLockedChest != null && spawnedLockedChest.activeSelf)
        {
            Debug.Log("ℹ️ Chest bloccata già spawnata - skip");
            return;
        }

        // Se prefab non assegnato, crea una chest fallback minimale
        if (lockedChestPrefab != null)
            spawnedLockedChest = Instantiate(lockedChestPrefab, CHEST_LOCKED_POS, Quaternion.identity);
        else
            spawnedLockedChest = CreateChestFallback(CHEST_LOCKED_POS, true);

        spawnedLockedChest.name = "LockedChest_Tutorial";
        MarkAsQuestSpawnedNoWorldSave(spawnedLockedChest); // ✅ FLAG

        // Configura ChestInteractable (campi privati) così gli eventi riportano chestID/questID coerenti
        var chestInteractable = spawnedLockedChest.GetComponent<ChestInteractable>();
        if (chestInteractable != null)
        {
            var chestIDField = typeof(ChestInteractable).GetField("chestID",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var questIDField = typeof(ChestInteractable).GetField("associatedQuestID",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            chestIDField?.SetValue(chestInteractable, "locked_chest_tutorial");
            questIDField?.SetValue(chestInteractable, "tutorial_quest");
            Debug.Log($"🔧 Configured locked chest: ID=locked_chest_tutorial, Quest=tutorial_quest");
        }

        Debug.Log($"🗝️ Locked chest spawned at {CHEST_LOCKED_POS}");
    }

    /// <summary>
    /// Spawna chest sbloccata e la configura (via reflection) con ID e quest associata.
    /// </summary>
    private void SpawnUnlockedChest()
    {
        if (spawnedUnlockedChest != null && spawnedUnlockedChest.activeSelf)
        {
            Debug.Log("ℹ️ Chest sbloccata già spawnata - skip");
            return;
        }

        if (unlockedChestPrefab != null)
            spawnedUnlockedChest = Instantiate(unlockedChestPrefab, CHEST_UNLOCKED_POS, Quaternion.identity);
        else
            spawnedUnlockedChest = CreateChestFallback(CHEST_UNLOCKED_POS, false);

        spawnedUnlockedChest.name = "UnlockedChest_Tutorial";
        MarkAsQuestSpawnedNoWorldSave(spawnedUnlockedChest); // ✅ FLAG

        var chestInteractable = spawnedUnlockedChest.GetComponent<ChestInteractable>();
        if (chestInteractable != null)
        {
            var chestIDField = typeof(ChestInteractable).GetField("chestID",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var questIDField = typeof(ChestInteractable).GetField("associatedQuestID",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            chestIDField?.SetValue(chestInteractable, "unlocked_chest_tutorial");
            questIDField?.SetValue(chestInteractable, "tutorial_quest");
            Debug.Log($"🔧 Configured unlocked chest: ID=unlocked_chest_tutorial, Quest=tutorial_quest");
        }

        Debug.Log($"📦 Unlocked chest spawned at {CHEST_UNLOCKED_POS}");
    }

    /// <summary>
    /// Spawna la chiave (Rusty Key). Se prefab mancante, crea fallback pickable.
    /// </summary>
    private void SpawnKey()
    {
        if (spawnedKey != null && spawnedKey.activeSelf)
        {
            Debug.Log("ℹ️ Chiave già spawnata - skip");
            return;
        }

        if (keyItemPrefab != null)
            spawnedKey = Instantiate(keyItemPrefab, KEY_POS, Quaternion.identity);
        else
            spawnedKey = CreateKeyFallback(KEY_POS);

        spawnedKey.name = "RustyKey_Tutorial";
        MarkAsQuestSpawnedNoWorldSave(spawnedKey); // ✅ FLAG

        Debug.Log($"🔑 Key spawned at {KEY_POS}");
    }

    private GameObject CreateChestFallback(Vector3 position, bool isLocked)
    {
        GameObject chest = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chest.transform.position = position;
        chest.transform.localScale = new Vector3(1.5f, 1f, 1.5f);
        chest.tag = "Interactable";

        var collider = chest.GetComponent<BoxCollider>();
        collider.isTrigger = true;

        var chestInteractable = chest.AddComponent<ChestInteractable>();

        var chestIDField = typeof(ChestInteractable).GetField("chestID",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var questIDField = typeof(ChestInteractable).GetField("associatedQuestID",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var isLockedField = typeof(ChestInteractable).GetField("isLocked",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var requiredKeyField = typeof(ChestInteractable).GetField("requiredKeyItem",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        chestIDField?.SetValue(chestInteractable, isLocked ? "locked_chest_tutorial" : "unlocked_chest_tutorial");
        questIDField?.SetValue(chestInteractable, "tutorial_quest");
        isLockedField?.SetValue(chestInteractable, isLocked);

        if (isLocked)
        {
            requiredKeyField?.SetValue(chestInteractable, "Rusty Key");
        }

        var renderer = chest.GetComponent<Renderer>();
        renderer.material.color = isLocked ? Color.red : Color.green;

        return chest;
    }

    private GameObject CreateKeyFallback(Vector3 position)
    {
        GameObject key = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        key.transform.position = position + Vector3.up * 0.5f;
        key.transform.localScale = Vector3.one * 0.3f;
        key.tag = "Pickable";

        var collider = key.GetComponent<SphereCollider>();
        collider.isTrigger = true;

        var pickable = key.AddComponent<SimplePickable>();
        SetPrivateField(pickable, "itemName", "Rusty Key");
        SetPrivateField(pickable, "itemID", 9999);
        SetPrivateField(pickable, "itemDescription", "An old rusty key for the tutorial chest");

        var rarityField = typeof(BasePickable).GetField("rarity",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (rarityField != null)
        {
            rarityField.SetValue(pickable, ItemRarity.Common);
        }

        var questItemField = typeof(BasePickable).GetField("isQuestItem",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (questItemField != null)
        {
            questItemField.SetValue(pickable, true);
        }

        var renderer = key.GetComponent<Renderer>();
        renderer.material.color = Color.yellow;

        return key;
    }

    private void SetPrivateField(object obj, string fieldName, object value)
    {
        var field = obj.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            field.SetValue(obj, value);
        }
    }

    private void SetupChestTracking(GameObject chest, bool isLocked)
    {
        var tracker = new TutorialChestTracker(chest, isLocked);
        chestTrackers.Add(tracker);
    }

    private IEnumerator MonitorPhase2Interaction()
    {
        Debug.Log("📋 Monitoring Phase 2: Interactions");

        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.OnItemAdded += OnItemPickedUp;
        }

        Dictionary<EquipmentSlot, bool> previousEquipState = new Dictionary<EquipmentSlot, bool>();
        InitializeEquipmentTracking(previousEquipState);

        while (!AllPhase2Completed())
        {
            // Controllo inventario aperto
            if (!hasOpenedInventory)
            {
                var inventoryManager = FindObjectOfType<InventoryManager>();
                if (inventoryManager != null && inventoryManager.IsInventoryOpen)
                {
                    hasOpenedInventory = true;
                    QuestManager.Instance?.UpdateObjective("tutorial_quest", "open_inventory");
                    Debug.Log("✅ Learned: Open Inventory (I)");
                }
            }

            // Controllo equip/unequip
            if (!hasEquippedItem || !hasUnequippedItem)
            {
                CheckEquipmentChanges(previousEquipState);
            }

            yield return new WaitForSeconds(0.1f);
        }

        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.OnItemAdded -= OnItemPickedUp;
        }

        PlayPhaseCompleteSound();
        Debug.Log("🎉 Phase 2 completed! Starting Phase 3...");
        StartPhase3Finale();
    }

    private void InitializeEquipmentTracking(Dictionary<EquipmentSlot, bool> trackingDict)
    {
        var equipmentSystem = FindObjectOfType<EquipmentSystem>();
        if (equipmentSystem == null) return;

        foreach (EquipmentSlot slot in System.Enum.GetValues(typeof(EquipmentSlot)))
        {
            if (slot == EquipmentSlot.None) continue;

            InventoryItem equippedItem = equipmentSystem.GetEquippedItem(CharacterSlot.Shito, slot);
            trackingDict[slot] = (equippedItem != null);
        }
    }

    private void CheckEquipmentChanges(Dictionary<EquipmentSlot, bool> previousState)
    {
        var equipmentSystem = FindObjectOfType<EquipmentSystem>();
        if (equipmentSystem == null) return;

        foreach (EquipmentSlot slot in System.Enum.GetValues(typeof(EquipmentSlot)))
        {
            if (slot == EquipmentSlot.None) continue;

            InventoryItem currentItem = equipmentSystem.GetEquippedItem(CharacterSlot.Shito, slot);
            bool currentlyEquipped = (currentItem != null);
            bool wasEquipped = previousState.ContainsKey(slot) && previousState[slot];

            if (!hasEquippedItem && !wasEquipped && currentlyEquipped)
            {
                hasEquippedItem = true;
                QuestManager.Instance?.UpdateObjective("tutorial_quest", "equip_item");
                Debug.Log($"✅ Learned: Equip Item (Slot: {slot}, Item: {currentItem.itemName})");
            }

            if (!hasUnequippedItem && wasEquipped && !currentlyEquipped)
            {
                hasUnequippedItem = true;
                QuestManager.Instance?.UpdateObjective("tutorial_quest", "unequip_item");
                Debug.Log($"✅ Learned: Unequip Item (Slot: {slot})");
            }

            previousState[slot] = currentlyEquipped;
        }
    }

    /// <summary>
    /// Callback inventory: usata qui per verificare pickup della Rusty Key.
    /// PATCH: rende il match robusto anche su itemID (se rustyKeyItemID >= 0).
    /// </summary>
    private void OnItemPickedUp(InventoryItem item)
    {
        if (item == null) return;

        bool nameMatch = !string.IsNullOrEmpty(item.itemName) && item.itemName.Contains("Rusty Key");
        bool idMatch = (rustyKeyItemID >= 0 && item.itemID == rustyKeyItemID);

        if (!hasPickedUpKey && (nameMatch || idMatch))
        {
            hasPickedUpKey = true;
            QuestManager.Instance?.UpdateObjective("tutorial_quest", "pickup_key");
            Debug.Log("✅ Learned: Pick Up Item (E)");
        }
    }

    private bool AllPhase2Completed()
    {
        return hasPickedUpKey &&
               hasOpenedLockedChest &&
               hasOpenedUnlockedChest &&
               hasOpenedInventory &&
               hasEquippedItem &&
               hasUnequippedItem;
    }

    private void StartPhase3Finale()
    {
        Debug.Log("📋 Starting Phase 3: Finale");
        SpawnVitruvianMan();
        ActivateObjective("talk_vitruvian");
    }

    private void SpawnVitruvianMan()
    {
        GameObject existingVitruvian = GameObject.Find("Vitruvian_Man_Tutorial");
        if (existingVitruvian != null)
        {
            Debug.Log("ℹ️ Vitruvian Man già presente - skip");
            return;
        }

        GameObject vitruvianMan;

        if (vitruvianManPrefab != null)
        {
            vitruvianMan = Instantiate(vitruvianManPrefab, VITRUVIAN_POS, Quaternion.identity);
        }
        else
        {
            vitruvianMan = CreateVitruvianManFallback();
        }

        vitruvianMan.name = "Vitruvian_Man_Tutorial";
        MarkAsQuestSpawnedNoWorldSave(vitruvianMan);

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded += OnVitruvianDialogueEnded;
        }

        Debug.Log($"👤 Vitruvian Man spawned at {VITRUVIAN_POS}");
    }

    private GameObject CreateVitruvianManFallback()
    {
        GameObject vitruvianMan = new GameObject("Vitruvian_Man_Tutorial");
        vitruvianMan.transform.position = VITRUVIAN_POS;

        var collider = vitruvianMan.AddComponent<SphereCollider>();
        collider.radius = 2f;
        collider.isTrigger = true;

        vitruvianMan.tag = "Interactable";

        var npcDialogue = vitruvianMan.AddComponent<NPCDialogue>();
        npcDialogue.SetNPCName("Vitruvian Man");
        npcDialogue.SetInteractionText("Talk to Vitruvian Man");

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.transform.SetParent(vitruvianMan.transform);
        visual.transform.localPosition = Vector3.up;
        visual.transform.localScale = new Vector3(1f, 2f, 1f);
        Destroy(visual.GetComponent<Collider>());

        var renderer = visual.GetComponent<Renderer>();
        renderer.material.color = Color.cyan;

        Debug.Log("👤 Vitruvian Man fallback created");
        return vitruvianMan;
    }

    /// <summary>
    /// FINE DIALOGO VITRUVIANO
    /// PRIMA: Invoke(AdvanceToNextWorld, 3f)
    /// ORA: start battle in BattleArena e alla WIN si va al DarkWorld (router + BattleEndState).
    /// </summary>
    private void OnVitruvianDialogueEnded(DialogueTree tree)
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.UpdateObjective("tutorial_quest", "talk_vitruvian");
            Debug.Log("✅ Tutorial completed! 🎉");

            // ✅ LASCIA COME PRIMA: SFX sopra la musica, nessun loop, nessuno stop musica
            PlayPhaseCompleteSound();
            PlayQuestCompleteSound();
            AudioManager.instance.PlaySFX("victory_music");

            // ✅ PATCH CORRETTA: Configura il router per avanzare mondo dopo la battaglia
            // MODIFICATO: Usa SetNextAction() invece di Set()
            BattlePostActionRouter.SetNextAction(BattlePostActionRouter.PostBattleAction.AdvanceWorld);
            Debug.Log($"[TutorialQuest] BattlePostActionRouter configurato: {BattlePostActionRouter.NextAction}");

            // Avvia battaglia in BattleArena (additiva) dopo un delay per far finire suoni/UI
            StartCoroutine(StartVitruvianBattleAfterDelay(startBattleDelaySeconds));
        }

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded -= OnVitruvianDialogueEnded;
        }
    }

    /// <summary>
    /// PATCH: avvia la battaglia additiva in BattleArena usando il flusso già esistente
    /// (TemporarySceneManager.StartBattle(enemyParty)).
    /// </summary>
    private IEnumerator StartVitruvianBattleAfterDelay(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        // Se non hai impostato nemici, non soft-lockare: avanza comunque
        if (vitruvianBattleEnemies == null || vitruvianBattleEnemies.Count == 0)
        {
            Debug.LogWarning("[TutorialQuest] vitruvianBattleEnemies vuoto: salto battle e avanzo mondo.");
            AdvanceToNextWorld();
            yield break;
        }

        // Lock battle (coerente col roaming)
        if (EnemyBattleCoordinator.Instance != null)
        {
            EnemyBattleCoordinator.Instance.TriggerBattle();
            EnemyBattleCoordinator.Instance.MarkBattleEntered();
        }

        // Start battle additiva in BattleArena
        if (TemporarySceneManager.Instance != null)
        {
            BattleMusicController.Instance?.StartBattleMusic();
            TemporarySceneManager.Instance.StartBattle(vitruvianBattleEnemies);
        }
        else
        {
            Debug.LogError("[TutorialQuest] TemporarySceneManager.Instance NULL! Avanzo mondo per non soft-lockare.");

            if (EnemyBattleCoordinator.Instance != null)
                EnemyBattleCoordinator.Instance.MarkBattleEnded();

            AdvanceToNextWorld();
        }
    }

    private void AdvanceToNextWorld()
    {
        if (WorldQuestManager.Instance != null)
        {
            WorldQuestManager.Instance.AdvanceToNextWorld();
        }
        else
        {
            Debug.LogError("❌ WorldQuestManager not found! Cannot advance to next world.");
        }
    }

    private void ActivateObjective(string objectiveID)
    {
        var objective = tutorialQuest.GetObjective(objectiveID);
        if (objective != null)
        {
            objective.isActive = true;
            Debug.Log($"🎯 Objective activated: {objective.description}");
        }
    }

    private void OnTutorialObjectiveCompleted(Quest quest, QuestObjective objective)
    {
        if (quest.questID != "tutorial_quest") return;
        Debug.Log($"🎯 Tutorial objective completed: {objective.description}");
    }

    private void SubscribeToChestEvents()
    {
        ChestEvents.OnChestOpened += OnChestOpened;
        ChestEvents.OnChestUnlocked += OnChestUnlocked;
        Debug.Log("✅ Subscribed to chest events");
    }

    private void UnsubscribeFromChestEvents()
    {
        ChestEvents.OnChestOpened -= OnChestOpened;
        ChestEvents.OnChestUnlocked -= OnChestUnlocked;
        Debug.Log("✅ Unsubscribed from chest events");
    }

    private void OnChestOpened(string chestID, string questID)
    {
        if (questID != "tutorial_quest") return;

        Debug.Log($"🎯 Chest opened for tutorial: {chestID}");
        switch (chestID)
        {
            case "locked_chest_tutorial":
                if (!hasOpenedLockedChest)
                {
                    hasOpenedLockedChest = true;
                    QuestManager.Instance?.UpdateObjective("tutorial_quest", "open_locked_chest");
                    Debug.Log("✅ Tutorial: Locked chest opened - objective updated!");
                }
                break;

            case "unlocked_chest_tutorial":
                if (!hasOpenedUnlockedChest)
                {
                    hasOpenedUnlockedChest = true;
                    QuestManager.Instance?.UpdateObjective("tutorial_quest", "open_unlocked_chest");
                    Debug.Log("✅ Tutorial: Unlocked chest opened - objective updated!");
                }
                break;
        }
    }

    private void OnChestUnlocked(string chestID, string questID)
    {
        if (questID != "tutorial_quest") return;
        Debug.Log($"🔓 Chest unlocked: {chestID}");
    }

    private void OnDestroy()
    {
        if (monitorPhase1Coroutine != null)
            StopCoroutine(monitorPhase1Coroutine);

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnObjectiveCompleted -= OnTutorialObjectiveCompleted;
        }

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded -= OnVitruvianDialogueEnded;
        }

        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.OnItemAdded -= OnItemPickedUp;
        }

        UnsubscribeFromChestEvents();
    }
}
