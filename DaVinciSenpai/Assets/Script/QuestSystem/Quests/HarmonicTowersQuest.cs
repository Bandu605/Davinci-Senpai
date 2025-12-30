// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/HarmonicTowerQuest.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine.UI;

/// <summary>
/// Main quest controller for the "Harmonic Towers" storyline.
/// Responsibilities:
/// - Registers and/or resumes the quest "harmonic_towers"
/// - Manages phase progression:
///   Phase 1: Talk to the Lady with Ermine (optionally blocks player from leaving area)
///   Phase 2: Fix N harmonic towers (supports developer skip cheats + save resume)
///   Phase 3: Find/talk to the Musician and complete the quest
/// - Spawns and binds NPCs (Lady/Musician), including idempotent binding after save load
/// - Handles AudioManager integration for:
///   - Quest SFX (start/progress/phase complete/quest complete)
///   - Dynamic music tracks based on towers fixed
/// - Updates HUD via reflection when needed (safe fallback if method missing)
/// </summary>
public class HarmonicTowersQuest : MonoBehaviour
{
    // -----------------------------
    // Quest Configuration
    // -----------------------------

    [Header("Quest Configuration")]
    [SerializeField] private int requiredTowers = 4;              // Number of towers required to complete phase 2
    [SerializeField] private GameObject ladyWithErminePrefab;      // NPC prefab used for Phase 1
    [SerializeField] private GameObject musicianPrefab;            // NPC prefab used for Phase 3
    [SerializeField] private Transform ladySpawnPoint;             // Optional spawn point for Lady
    [SerializeField] private Transform musicianSpawnPoint;         // Optional spawn point for Musician
    [SerializeField] private string combatSceneName = "MusicianCombat"; // Reserved for potential combat scene flow
    [SerializeField] private Transform postCombatTeleportPoint;         // Reserved for post-combat teleport flow

    // -----------------------------
    // Area Restriction (Phase 1)
    // -----------------------------

    [Header("Area Restriction - Blocca Player")]
    [SerializeField] private GameObject areaRestrictionObject;     // Object enabling/disabling player area restriction

    // -----------------------------
    // Developer Cheats
    // -----------------------------

    [Header("Developer Cheats - Skip Puzzles")]
    [SerializeField] private bool skipBallTower = false;           // Force-complete BallTower
    [SerializeField] private bool skipCodeTower = false;           // Force-complete CodeTower
    [SerializeField] private bool skipLeverTower = false;          // Force-complete LeverTower
    [SerializeField] private bool skipWalkTower = false;           // Force-complete WalkTower

    // -----------------------------
    // Music Configuration
    // -----------------------------

    [Header("Music Configuration")]
    [SerializeField] private AudioClip track1; // Phase 1 / 0 towers fixed
    [SerializeField] private AudioClip track2; // 1 tower fixed
    [SerializeField] private AudioClip track3; // 2 towers fixed
    [SerializeField] private AudioClip track4; // 3 towers fixed
    [SerializeField] private AudioClip track5; // 4 towers fixed (or final stage)

    // -----------------------------
    // Quest Audio SFX
    // -----------------------------

    [Header("Audio Settings")]
    [SerializeField] private AudioClip questStartSound;        // Quest start SFX
    [SerializeField] private AudioClip questCompleteSound;     // Quest complete SFX
    [SerializeField] private AudioClip towerProgressSound;     // Tower fixed / progress SFX
    [SerializeField] private AudioClip phaseCompleteSound;     // Phase completion SFX
    [SerializeField] private float questVolume = 1.0f;         // Volume multiplier for quest-level SFX

    // -----------------------------
    // Auto-start
    // -----------------------------

    [Header("Auto Start Settings")]
    [SerializeField] private bool autoStartQuest = true;       // Automatically start quest if not active

    // -----------------------------
    // Runtime State
    // -----------------------------

    private Quest harmonicTowersQuest;                         // Runtime quest instance registered in QuestManager
    private int fixedTowersCount = 0;                          // Local progress counter for towers fixed (Phase 2)
    private List<HarmonicTower> towers = new List<HarmonicTower>(); // Cached list of towers in the scene
    private bool questCompleted = false;                       // True once Phase 3 finishes

    // NPC instances spawned/bound by this quest.
    private GameObject spawnedLady;
    private GameObject spawnedMusician;

    private bool musicianSpawned = false;                      // Prevents double spawn in gameplay
    private bool inCombat = false;                             // Reserved for combat flow (not fully used here)
    private bool questStarted = false;                         // Guard to prevent double initialization

    // Phase flags (used both for progression and save resuming).
    private bool phase1Completed = false;                      // Talked to Lady
    private bool phase2Completed = false;                      // Fixed required towers
    private bool phase3Completed = false;                      // Talked to Musician

    // Cached specialized tower references (for developer cheats).
    private BallTower ballTower;
    private CodeTower codeTower;
    private LeverTower leverTower;
    private WalkTower walkTower;

    // Save/Load flag:
    // True when resuming from save state, used to avoid respawning NPCs that the save system already restored.
    private bool loadingFromSave = false; // ⭐⭐ Flag per caricamento da salvataggio

    // -----------------------------
    // Unity Lifecycle / Boot
    // -----------------------------

    /// <summary>
    /// Entry point:
    /// Starts a coroutine that waits for managers (QuestManager, DialogueManager, AudioManager)
    /// and then either starts or resumes the quest depending on current state.
    /// </summary>
    private void Start()
    {
        Debug.Log("🎬 HarmonicTowersQuest Start chiamato");
        StartCoroutine(InitializeAndStartQuest());
    }

    /// <summary>
    /// Waits for required singleton managers, sets up dialogue hooks, registers the quest,
    /// and then:
    /// - Auto-starts if not active and autoStartQuest is enabled
    /// - Resumes if already active (e.g., loaded from save)
    /// - Otherwise stays idle (manual start)
    /// </summary>
    private IEnumerator InitializeAndStartQuest()
    {
        Debug.Log("🔄 Inizializzazione quest...");

        // Wait until QuestManager singleton is ready.
        while (QuestManager.Instance == null)
        {
            Debug.Log("⏳ In attesa di QuestManager...");
            yield return new WaitForSeconds(0.1f);
        }

        Debug.Log("✅ QuestManager trovato");

        // Ensure AudioManager is available and remove any unintended local AudioSource.
        yield return StartCoroutine(InitializeAudioManager());

        // Wait until DialogueManager singleton is ready.
        while (DialogueManager.Instance == null)
        {
            Debug.Log("⏳ In attesa di DialogueManager...");
            yield return new WaitForSeconds(0.1f);
        }

        Debug.Log("✅ DialogueManager trovato");

        // Safe subscriptions (idempotent re-bind on load is handled elsewhere).
        DialogueManager.Instance.OnCustomEventTriggered += OnDialogueCustomEvent;
        DialogueManager.Instance.OnDialogueEnded += OnLadyDialogueEnded;

        yield return new WaitForSeconds(0.5f);

        // Register quest definition (if not already active).
        RegisterQuest();

        yield return new WaitForSeconds(0.2f);

        // If quest isn't marked started yet, decide whether to start/resume.
        if (!questStarted)
        {
            bool isQuestActive = QuestManager.Instance.IsQuestActive("harmonic_towers");
            Debug.Log($"🔍 Stato quest harmonic_towers: {isQuestActive}");

            if (!isQuestActive && autoStartQuest)
            {
                // Fresh start (auto-start).
                Debug.Log("🚀 Nessuna quest attiva - avvio automatico Harmonic Towers");
                bool started = QuestManager.Instance.StartQuest("harmonic_towers");

                if (started)
                {
                    Debug.Log("🗼 Harmonic Towers quest started automatically!");
                    questStarted = true;

                    // Quest start SFX.
                    PlayQuestSound(questStartSound, "quest_start");

                    yield return new WaitForSeconds(0.3f);

                    // Ensure HUD is in sync with quest state.
                    ForceHUDRefresh();

                    // Fresh run: not loading from save.
                    loadingFromSave = false;

                    // Phase 1 start.
                    StartPhase1Directly();
                }
                else
                {
                    Debug.LogError("❌ Failed to start harmonic towers quest!");
                }
            }
            else if (isQuestActive)
            {
                // Quest already active => resume from save state.
                Debug.Log("ℹ️ Harmonic Towers quest already active from save - resuming");
                questStarted = true;

                yield return new WaitForSeconds(0.2f);
                ForceHUDRefresh();

                ResumeQuestFromSave();
            }
            else
            {
                // Quest not active and auto-start disabled: wait for manual start.
                Debug.Log("⏸️ Harmonic Towers quest non attiva - in attesa di avvio manuale");
            }
        }
    }

    // -----------------------------
    // Save/Load Reactivation
    // -----------------------------

    /// <summary>
    /// Called externally after a load to rebind listeners and restore state.
    /// </summary>
    /// <param name="fromSave">True if called due to save-load restoration.</param>
    public void ReactivateAfterLoad(bool fromSave = false) // ⭐⭐ Aggiunto parametro
    {
        Debug.Log($"🔄 HarmonicTowersQuest: ReactivateAfterLoad chiamato (fromSave: {fromSave})");
        loadingFromSave = fromSave;

        // Get active quest instance from QuestManager.
        harmonicTowersQuest = QuestManager.Instance.GetActiveQuest("harmonic_towers");

        // Only restore if quest is active.
        if (harmonicTowersQuest != null && harmonicTowersQuest.status == QuestStatus.Active)
        {
            Debug.Log("🔄 Ripristino stato Harmonic Towers...");

            // Restore phase flags and progress from objectives.
            RestoreObjectiveStates();

            // Ensure no double subscriptions, then rebind.
            ReactivateAllEventListeners();

            // Restore tower list, tower fixed counts and tower listeners.
            RestoreTowerStates();

            // On load only: try to bind to NPCs already restored by save system.
            if (loadingFromSave)
            {
                CheckAndBindExistingNPCs();
            }

            // Restart the correct phase based on completed objectives.
            if (phase3Completed)
            {
                Debug.Log("🔄 Quest già completata");
                questCompleted = true;
                DeactivateAreaRestriction();
            }
            else if (phase2Completed)
            {
                Debug.Log("🔄 Riprendo dalla Fase 3");
                DeactivateAreaRestriction();
                StartPhase3();
            }
            else if (phase1Completed)
            {
                Debug.Log("🔄 Riprendo dalla Fase 2");
                DeactivateAreaRestriction();
                UpdateHUDToShowTowersOnly();
                StartPhase2();
            }
            else
            {
                Debug.Log("🔄 Riprendo dalla Fase 1");
                StartPhase1Directly();
            }

            Debug.Log("✅ HarmonicTowersQuest riattivata");
        }
    }

    /// <summary>
    /// Save-load helper:
    /// Only performs binding to already existing NPC instances (does NOT prevent future gameplay spawns).
    /// The assumption is that the save system might already have re-instantiated these objects.
    /// </summary>
    private void CheckAndBindExistingNPCs()
    {
        Debug.Log("🔍 [HARMONIC TOWERS] Binding NPC già presenti (senza impedire spawn in gameplay)...");

        // Bind Lady if already present.
        var existingLady = GameObject.Find("Lady_with_Ermine_Quest");
        if (existingLady != null)
        {
            spawnedLady = existingLady;
            Debug.Log("✅ Dama trovata in scena (da save) - binding reference");

            // Idempotent setup.
            SetupLadyDialogue();
        }

        // Bind Musician if already present.
        var existingMusician = GameObject.Find("Mysterious_Musician_Quest");
        if (existingMusician != null)
        {
            spawnedMusician = existingMusician;
            musicianSpawned = true;
            Debug.Log("✅ Musicista trovato in scena (da save) - binding reference");

            // Idempotent setup.
            SetupMusicianDialogue();
        }
    }

    /// <summary>
    /// Reconstructs phase flags and fixed tower progress from quest objectives.
    /// </summary>
    private void RestoreObjectiveStates()
    {
        if (harmonicTowersQuest == null) return;

        foreach (var objective in harmonicTowersQuest.objectives)
        {
            switch (objective.objectiveID)
            {
                case "talk_to_lady":
                    phase1Completed = objective.IsCompleted;
                    break;

                case "fix_towers":
                    fixedTowersCount = objective.currentProgress;
                    phase2Completed = objective.IsCompleted;
                    break;

                case "find_musician":
                    phase3Completed = objective.IsCompleted;
                    break;
            }
        }

        Debug.Log($"📊 Stato obiettivi: Phase1={phase1Completed}, Towers={fixedTowersCount}/{requiredTowers}, Phase3={phase3Completed}");
    }

    /// <summary>
    /// Rebinds tower list and tower event handlers, and recalculates actual fixed towers.
    /// </summary>
    private void RestoreTowerStates()
    {
        FindAllTowers();

        int actuallyFixed = 0;
        foreach (var tower in towers)
        {
            // Ensure no duplicate listeners.
            tower.OnTowerFixed -= OnTowerFixed;
            tower.OnTowerFixed += OnTowerFixed;

            if (tower.IsFixed)
                actuallyFixed++;
        }

        Debug.Log($"🗼 Stato torri ripristinato: {actuallyFixed}/{towers.Count} fissate");

        // Set music consistent with progress.
        UpdateTowerMusicForResume();
    }

    /// <summary>
    /// Rebinds all required event listeners in an idempotent way (detach then attach).
    /// Prevents duplicate invocation after multiple loads/reactivations.
    /// </summary>
    private void ReactivateAllEventListeners()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnObjectiveCompleted -= OnQuestObjectiveCompleted;
            QuestManager.Instance.OnObjectiveCompleted += OnQuestObjectiveCompleted;
        }

        if (DialogueManager.Instance != null)
        {
            // Detach first to avoid duplicates.
            DialogueManager.Instance.OnCustomEventTriggered -= OnDialogueCustomEvent;
            DialogueManager.Instance.OnDialogueEnded -= OnLadyDialogueEnded;
            DialogueManager.Instance.OnDialogueEnded -= OnMusicianDialogueEnded;

            // Reattach.
            DialogueManager.Instance.OnCustomEventTriggered += OnDialogueCustomEvent;
            DialogueManager.Instance.OnDialogueEnded += OnLadyDialogueEnded;
            DialogueManager.Instance.OnDialogueEnded += OnMusicianDialogueEnded;
        }

        Debug.Log("🔗 Tutti gli eventi riattivati per HarmonicTowersQuest");
    }

    // -----------------------------
    // Audio Initialization / Helpers
    // -----------------------------

    /// <summary>
    /// Ensures AudioManager is ready, and removes any local AudioSource from this object
    /// to avoid double-music or unintended audio layering.
    /// Optionally plays initial track (track1) as a smoke test.
    /// </summary>
    private IEnumerator InitializeAudioManager()
    {
        Debug.Log("🎵 Initializing AudioManager connection for Harmonic Towers...");

        float timeout = 5f;
        float timer = 0f;

        // Wait for AudioManager singleton with timeout.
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

        // Defensive: remove accidental local AudioSource to keep audio centralized.
        AudioSource localSource = GetComponent<AudioSource>();
        if (localSource != null)
        {
            Debug.LogError("❌ TROVATO AudioSource LOCALE su HarmonicTowersQuest - RIMUOVO!");
            DestroyImmediate(localSource);
        }

        // Optional: test initial track.
        if (track1 != null)
        {
            Debug.Log($"🎵 Testing initial music: {track1.name}");
            PlayMusicTrackWithFade(track1);
        }
    }

    /// <summary>
    /// Wrapper around AudioManager music playback with fade.
    /// Handles:
    /// - Null track guard
    /// - Avoiding re-playing the same track if already active
    /// - Fallback search for AudioManager instance if singleton is missing
    /// </summary>
    private void PlayMusicTrackWithFade(AudioClip track)
    {
        if (track == null)
        {
            Debug.LogWarning("⚠️ Track is null - cannot play");
            return;
        }

        if (AudioManager.instance != null)
        {
            // Do nothing if the requested track is already playing.
            if (AudioManager.instance.musicSource != null &&
                AudioManager.instance.musicSource.clip == track &&
                AudioManager.instance.musicSource.isPlaying)
            {
                Debug.Log($"🎵 Track {track.name} already playing - no change needed");
                return;
            }

            Debug.Log($"🎵 Requesting AudioManager to play with fade: {track.name}");
            AudioManager.instance.PlayMusicWithFade(track);
        }
        else
        {
            // Defensive fallback path.
            Debug.LogError($"❌ AudioManager.instance not found! Cannot play: {track.name}");
            AudioManager fallbackManager = FindObjectOfType<AudioManager>();
            if (fallbackManager != null)
            {
                Debug.Log($"🔧 Found fallback AudioManager: {fallbackManager.gameObject.name}");
                fallbackManager.PlayMusicWithFade(track);
            }
            else
            {
                Debug.LogError("❌ No AudioManager found in scene! Audio will not play.");
            }
        }
    }

    /// <summary>
    /// Central quest SFX helper:
    /// - If clip is assigned, plays it with questVolume
    /// - Otherwise plays fallback string ID via AudioManager database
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

    // -----------------------------
    // Phase 1 (Lady)
    // -----------------------------

    /// <summary>
    /// Starts Phase 1 without going through StartPhase1() indirection.
    /// Used for:
    /// - Fresh auto-start
    /// - Resume paths where phase selection is handled outside
    /// </summary>
    private void StartPhase1Directly()
    {
        Debug.Log("👸 FASE 1: Avvio diretto - Spawn Dama con Ermellino");
        InitializeMusicSystem();

        // On normal gameplay: always spawn (unless already present).
        // On load: if save system reinstantiated the NPC and reference exists, we keep it.
        SpawnLadyWithErmine();

        // HUD should show correct objective.
        UpdateHUDForCurrentQuest();

        // Optionally lock the player in the area until Phase 1 is complete.
        ActivateAreaRestriction();
    }

    /// <summary>
    /// Ensures music system is ready and starts track1 (Phase 1 baseline).
    /// </summary>
    private void InitializeMusicSystem()
    {
        // Defensive: ensure AudioManager exists.
        if (AudioManager.instance == null)
        {
            Debug.LogWarning("⚠️ AudioManager not found - searching...");
            AudioManager fallback = FindObjectOfType<AudioManager>();
            if (fallback == null)
            {
                Debug.LogError("❌ No AudioManager found in scene!");
                return;
            }
        }

        // Start base track.
        if (track1 != null)
        {
            PlayMusicTrackWithFade(track1);
            Debug.Log("🎵 Requested initial music via AudioManager WITH FADE");
        }
        else
        {
            Debug.LogError("❌ Track1 not assigned!");
        }
    }

    /// <summary>
    /// Manual quest start entry point (e.g., called by triggers or debug).
    /// </summary>
    public void StartHarmonicTowersQuest()
    {
        Debug.Log("🗼 StartHarmonicTowersQuest chiamato - Forzando avvio");

        PlayQuestSound(questStartSound, "quest_start");
        InitializeMusicSystem();

        // Manual start counts as fresh run.
        loadingFromSave = false;

        StartPhase1();
        UpdateHUDForCurrentQuest();
        ActivateAreaRestriction();
    }

    /// <summary>
    /// Phase 1 start: spawn the Lady.
    /// </summary>
    private void StartPhase1()
    {
        Debug.Log("👸 FASE 1: Spawn Dama con Ermellino");
        SpawnLadyWithErmine();
    }

    /// <summary>
    /// Enables the object that prevents the player from leaving an area.
    /// Used to ensure the narrative dialogue is not skipped.
    /// </summary>
    private void ActivateAreaRestriction()
    {
        if (areaRestrictionObject != null)
        {
            areaRestrictionObject.SetActive(true);
            Debug.Log("🚫 Area restriction activated - player cannot leave until talking to Lady");
        }
    }

    /// <summary>
    /// Disables the area restriction once Phase 1 is completed.
    /// Also plays an "unlock" SFX feedback.
    /// </summary>
    private void DeactivateAreaRestriction()
    {
        if (areaRestrictionObject != null)
        {
            areaRestrictionObject.SetActive(false);
            Debug.Log("✅ Area restriction deactivated - player can now explore");
            AudioManager.instance.PlaySFX("area_unlocked");
        }
    }

    /// <summary>
    /// Utility used as fallback spawn anchor if explicit spawn points aren't set.
    /// </summary>
    private Vector3 FindPlayerPosition()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) return player.transform.position;
        return Vector3.zero;
    }

    /// <summary>
    /// Spawns the Lady NPC if needed.
    /// Behavior:
    /// - On save load: if NPC already exists and reference is valid -> binds and skips respawn
    /// - On gameplay: if already spawned -> skip respawn
    /// - Otherwise instantiates prefab at spawn point (or near player)
    /// </summary>
    private void SpawnLadyWithErmine()
    {
        // Load path: NPC already present => bind reference and setup dialogue.
        if (loadingFromSave && spawnedLady != null && spawnedLady.activeSelf)
        {
            Debug.Log("ℹ️ Dama già presente (da save) - skip respawn, binding ok");
            SetupLadyDialogue();
            return;
        }

        // Gameplay path: if already present, do not respawn.
        if (!loadingFromSave && spawnedLady != null && spawnedLady.activeSelf)
        {
            Debug.Log("ℹ️ Dama già presente - non respawnata");
            return;
        }

        // If we had a stale reference (destroyed/disabled), clear it.
        if (spawnedLady != null && !spawnedLady.activeSelf)
        {
            spawnedLady = null;
        }

        // Determine spawn position.
        Vector3 spawnPos = ladySpawnPoint != null
            ? ladySpawnPoint.position
            : FindPlayerPosition() + Vector3.forward * 3f;

        Debug.Log($"👸 Tentativo di spawn Dama a: {spawnPos}");

        if (ladyWithErminePrefab != null)
        {
            spawnedLady = Instantiate(ladyWithErminePrefab, spawnPos, Quaternion.identity);
            spawnedLady.name = "Lady_with_Ermine_Quest";

            // Spatial spawn feedback SFX.
            AudioManager.instance.PlaySoundEffect3D("npc_spawn", spawnPos);

            // Setup dialogue triggers.
            SetupLadyDialogue();
            Debug.Log("✅ Dama spawnata con successo!");
        }
        else
        {
            // If prefab missing, fail-safe: allow quest to continue (prevents hard lock).
            Debug.LogError("❌ ladyWithErminePrefab non assegnato!");
            CompletePhase1();
        }
    }

    /// <summary>
    /// Configures the Lady NPC dialogue and attaches a completion trigger component.
    /// Idempotent by design (does not create duplicates).
    /// </summary>
    private void SetupLadyDialogue()
    {
        if (spawnedLady == null) return;

        var npcDialogue = spawnedLady.GetComponent<NPCDialogue>();
        if (npcDialogue != null)
        {
            Debug.Log("✅ NPCDialogue trovato sulla Dama");

            // Add or reuse completion trigger to avoid duplicates.
            var existingTrigger = spawnedLady.GetComponent<LadyDialogueCompletionTrigger>();
            if (existingTrigger == null)
            {
                existingTrigger = spawnedLady.AddComponent<LadyDialogueCompletionTrigger>();
            }
            existingTrigger.Initialize(this);

            // Optional debug check for DialogueManager presence.
            var dialogueManager = FindAnyObjectByType<DialogueManager>();
            if (dialogueManager != null)
            {
                Debug.Log("✅ DialogueManager trovato");
            }
            else
            {
                Debug.LogError("❌ DialogueManager non trovato!");
            }
        }
        else
        {
            // Fail-safe to avoid blocking quest if NPC is misconfigured.
            Debug.LogError("❌ NPCDialogue non trovato sulla Dama!");
            CompletePhase1();
        }
    }

    /// <summary>
    /// Dialogue ended callback for the Lady.
    /// In this implementation it only guards against double completion.
    /// The actual completion is triggered via custom event or trigger component.
    /// </summary>
    private void OnLadyDialogueEnded(DialogueTree tree)
    {
        Debug.Log("💬 Dialogo con Dama completato - OnLadyDialogueEnded chiamato");
        if (phase1Completed)
        {
            Debug.Log("ℹ️ Fase 1 già completata - ignorando");
            return;
        }
    }

    /// <summary>
    /// Called by the LadyDialogueCompletionTrigger to complete Phase 1 explicitly.
    /// </summary>
    public void CompleteLadyDialogue()
    {
        Debug.Log("🎯 CompleteLadyDialogue chiamato direttamente");
        if (!phase1Completed) CompletePhase1();
        else Debug.Log("ℹ️ Dialogo Dama già completato");
    }

    /// <summary>
    /// Completes Phase 1:
    /// - Plays phase completion sound
    /// - Unlocks area restriction
    /// - Updates quest objective "talk_to_lady"
    /// - Switches HUD to tower objective
    /// - Starts Phase 2
    /// </summary>
    private void CompletePhase1()
    {
        if (phase1Completed)
        {
            Debug.Log("ℹ️ Fase 1 già completata - ignorando");
            return;
        }

        Debug.Log("✅ FASE 1 COMPLETATA: Parlato con Dama");
        PlayQuestSound(phaseCompleteSound, "phase_complete");
        DeactivateAreaRestriction();

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.UpdateObjective("harmonic_towers", "talk_to_lady");
            Debug.Log("🎯 Obiettivo 'talk_to_lady' aggiornato");
        }
        else
        {
            Debug.LogError("❌ QuestManager non trovato durante il completamento fase 1!");
        }

        phase1Completed = true;

        // Swap HUD objective visibility and start Phase 2.
        UpdateHUDToShowTowersOnly();
        StartPhase2();
    }

    /// <summary>
    /// Sets HUD objective visibility to only show the tower fixing objective.
    /// </summary>
    private void UpdateHUDToShowTowersOnly()
    {
        Debug.Log("🔄 Aggiornamento HUD per mostrare solo obiettivo torri");
        if (harmonicTowersQuest == null) return;

        var talkObjective = harmonicTowersQuest.GetObjective("talk_to_lady");
        if (talkObjective != null) talkObjective.isActive = false;

        var towerObjective = harmonicTowersQuest.GetObjective("fix_towers");
        if (towerObjective != null) towerObjective.isActive = true;

        UpdateHUDForCurrentQuest();
    }

    // -----------------------------
    // Phase 2 (Fix Towers)
    // -----------------------------

    /// <summary>
    /// Starts Phase 2:
    /// - Enables fix_towers objective
    /// - Discovers all towers in scene
    /// - Updates HUD
    /// </summary>
    private void StartPhase2()
    {
        Debug.Log("🗼 FASE 2: Riparazione Torri Armoniche");

        var towerObjective = harmonicTowersQuest.GetObjective("fix_towers");
        if (towerObjective != null) towerObjective.isActive = true;

        FindAllTowers();

        Debug.Log($"🗼 Trovate {towers.Count} torri da riparare");
        UpdateHUDForCurrentQuest();
    }

    /// <summary>
    /// Finds all HarmonicTower instances and caches specialized tower types.
    /// Also:
    /// - Rebinds tower OnTowerFixed listener idempotently
    /// - Adjusts requiredTowers if fewer towers exist in the scene
    /// - Applies developer cheats with a small delay (to allow initialization)
    /// </summary>
    private void FindAllTowers()
    {
        HarmonicTower[] foundTowers = FindObjectsByType<HarmonicTower>(FindObjectsSortMode.None);

        towers.Clear();
        towers.AddRange(foundTowers);

        // Cache specialized towers for cheat toggles.
        ballTower = FindObjectOfType<BallTower>();
        codeTower = FindObjectOfType<CodeTower>();
        leverTower = FindObjectOfType<LeverTower>();
        walkTower = FindObjectOfType<WalkTower>();

        Debug.Log($"🗼 Found {towers.Count} Harmonic Towers in scene");
        Debug.Log($"🎯 Specific towers found - Ball: {ballTower != null}, Code: {codeTower != null}, Lever: {leverTower != null}, Walk: {walkTower != null}");

        // Idempotent event subscription (avoid double listeners).
        foreach (var tower in towers)
        {
            tower.OnTowerFixed -= OnTowerFixed;
            tower.OnTowerFixed += OnTowerFixed;
        }

        // If scene contains fewer towers than required, adjust objective target to prevent unwinnable state.
        if (towers.Count < requiredTowers)
        {
            requiredTowers = towers.Count;
            Debug.Log($"🔄 Adjusted required towers to: {requiredTowers}");

            var towerObjective = harmonicTowersQuest.GetObjective("fix_towers");
            if (towerObjective != null)
            {
                towerObjective.targetProgress = requiredTowers;
                towerObjective.description = "Repair Harmonic Towers";
            }
        }

        // Apply cheats after short delay to allow towers to finish their own Start().
        StartCoroutine(ApplyCheatsAfterInitialization());
    }

    /// <summary>
    /// Delayed cheat application to avoid race conditions during initialization.
    /// </summary>
    private IEnumerator ApplyCheatsAfterInitialization()
    {
        yield return new WaitForSeconds(1f);
        if (phase1Completed) ApplyDeveloperCheats();
    }

    /// <summary>
    /// Developer-only helper:
    /// Forces completion for selected towers, updates progress and objectives,
    /// and completes Phase 2 if necessary.
    /// </summary>
    private void ApplyDeveloperCheats()
    {
        if (!phase1Completed)
        {
            Debug.Log("⚠️ Cheats non applicabili: Fase 1 non completata");
            return;
        }

        int cheatedTowers = 0;
        var towersToCheat = new List<HarmonicTower>();

        // Collect towers to force-complete based on flags.
        if (skipBallTower && ballTower != null && !ballTower.IsFixed)
        {
            Debug.Log("🔧 DEVELOPER CHEAT: Skipping Ball Tower");
            towersToCheat.Add(ballTower);
        }
        if (skipCodeTower && codeTower != null && !codeTower.IsFixed)
        {
            Debug.Log("🔧 DEVELOPER CHEAT: Skipping Code Tower");
            towersToCheat.Add(codeTower);
        }
        if (skipLeverTower && leverTower != null && !leverTower.IsFixed)
        {
            Debug.Log("🔧 DEVELOPER CHEAT: Skipping Lever Tower");
            towersToCheat.Add(leverTower);
        }
        if (skipWalkTower && walkTower != null && !walkTower.IsFixed)
        {
            Debug.Log("🔧 DEVELOPER CHEAT: Skipping Walk Tower");
            towersToCheat.Add(walkTower);
        }

        // Apply cheat forcing.
        foreach (var tower in towersToCheat)
        {
            if (!tower.IsFixed)
            {
                ForceCompleteTower(tower);
                cheatedTowers++;
            }
        }

        // If any cheat applied, update music/hud and check phase completion.
        if (cheatedTowers > 0)
        {
            Debug.Log($"🔧 APPLICATI CHEATS PER {cheatedTowers} TORRI");
            UpdateTowerMusic();
            UpdateHUDForCurrentQuest();

            if (fixedTowersCount >= requiredTowers && !phase2Completed)
            {
                Debug.Log("🔧 Cheats hanno completato tutte le torri - completamento fase 2");
                CompletePhase2();
            }
        }
    }

    /// <summary>
    /// Forces a single tower completion:
    /// - Updates local counters and objective progress
    /// - Triggers QuestManager OnObjectiveCompleted event if objective just completed
    /// - Calls tower.ForceFixTower() to set tower state and play tower-level audio
    /// </summary>
    private void ForceCompleteTower(HarmonicTower tower)
    {
        if (tower.IsFixed)
        {
            Debug.Log($"⚠️ Torre {tower.gameObject.name} già fissata - skip");
            return;
        }

        // NOTE: This increments fixedTowersCount directly. Make sure this does not double count
        // if tower also emits OnTowerFixed later (ForceFixTower in tower may invoke it).
        fixedTowersCount++;

        var towerObjective = harmonicTowersQuest.GetObjective("fix_towers");
        if (towerObjective != null)
        {
            towerObjective.currentProgress = fixedTowersCount;
            towerObjective.description = "Repair Harmonic Towers";

            // Manually notify completion if needed (depends on QuestManager design).
            if (towerObjective.IsCompleted && !towerObjective.wasNotified)
            {
                towerObjective.wasNotified = true;
                QuestManager.Instance?.OnObjectiveCompleted?.Invoke(harmonicTowersQuest, towerObjective);
            }
        }

        // Force fix tower (may also invoke tower.OnTowerFixed => be careful about double increments).
        tower.ForceFixTower();

        Debug.Log($"🔧 Torre forzata: {tower.gameObject.name} - Totale: {fixedTowersCount}/{requiredTowers}");
    }

    /// <summary>
    /// Tower event callback (Phase 2):
    /// - Updates local progress and objective state
    /// - Plays progress SFX
    /// - Updates dynamic music
    /// - Completes Phase 2 if requiredTowers reached
    /// - Updates HUD
    /// </summary>
    private void OnTowerFixed(HarmonicTower tower)
    {
        if (questCompleted || !phase1Completed) return;

        fixedTowersCount++;
        Debug.Log($"🗼 Tower fixed! ({fixedTowersCount}/{requiredTowers})");

        PlayQuestSound(towerProgressSound, "tower_progress");

        var towerObjective = harmonicTowersQuest.GetObjective("fix_towers");
        if (towerObjective != null)
        {
            towerObjective.currentProgress = fixedTowersCount;
            towerObjective.description = "Repair Harmonic Towers";

            if (towerObjective.IsCompleted && !towerObjective.wasNotified)
            {
                towerObjective.wasNotified = true;
                QuestManager.Instance?.OnObjectiveCompleted?.Invoke(harmonicTowersQuest, towerObjective);
            }
        }

        UpdateTowerMusic();

        if (fixedTowersCount >= requiredTowers)
        {
            CompletePhase2();
        }

        UpdateHUDForCurrentQuest();
    }

    /// <summary>
    /// Changes background music track based on number of fixed towers (1..4).
    /// Uses AudioManager fading system and verifies the change shortly after.
    /// </summary>
    private void UpdateTowerMusic()
    {
        Debug.Log($"🎵 UpdateTowerMusic chiamato - fixedTowersCount: {fixedTowersCount}");

        AudioClip musicToPlay = null;
        switch (fixedTowersCount)
        {
            case 1: musicToPlay = track2; Debug.Log("🎵 1° Torre riparata - Cambio a Traccia 2 CON FADE"); break;
            case 2: musicToPlay = track3; Debug.Log("🎵 2° Torre riparata - Cambio a Traccia 3 CON FADE"); break;
            case 3: musicToPlay = track4; Debug.Log("🎵 3° Torre riparata - Cambio a Traccia 4 CON FADE"); break;
            case 4: musicToPlay = track5; Debug.Log("🎵 4° Torre riparata - Cambio a Traccia 5 CON FADE"); break;
            default:
                // For counts outside [1..4], no track change.
                Debug.Log($"🎵 Numero torri non gestito: {fixedTowersCount}");
                return;
        }

        if (musicToPlay == null)
        {
            Debug.LogError($"❌ Audio track for {fixedTowersCount} towers is null!");
            return;
        }

        if (AudioManager.instance == null || AudioManager.instance.musicSource == null)
        {
            Debug.LogError("❌ AudioManager.instance o musicSource NULL!");
            return;
        }

        // Avoid re-triggering if already playing.
        AudioSource currentSource = AudioManager.instance.musicSource;
        if (currentSource.clip == musicToPlay && currentSource.isPlaying)
        {
            Debug.Log($"🎵 Track {musicToPlay.name} already playing - skipping");
            return;
        }

        Debug.Log($"🎵 Calling AudioManager.PlayMusicWithFade({musicToPlay.name})");
        AudioManager.instance.PlayMusicWithFade(musicToPlay);

        // Optional verification (debug).
        StartCoroutine(VerifyMusicChange(musicToPlay));
    }

    /// <summary>
    /// Debug verification coroutine to confirm that AudioManager actually switched to expected track.
    /// </summary>
    private IEnumerator VerifyMusicChange(AudioClip expectedClip)
    {
        yield return new WaitForSeconds(0.2f);

        if (AudioManager.instance != null && AudioManager.instance.musicSource != null)
        {
            AudioSource ms = AudioManager.instance.musicSource;
            if (ms.clip == expectedClip && ms.isPlaying)
            {
                Debug.Log($"✅ Music change verified: {expectedClip.name} is playing correctly");
            }
            else
            {
                Debug.LogError("❌ Music change FAILED!");
                Debug.LogError($"   Expected: {expectedClip.name}");
                Debug.LogError($"   Current: {ms.clip?.name ?? "None"}");
                Debug.LogError($"   Is Playing: {ms.isPlaying}");
            }
        }
    }

    /// <summary>
    /// Completes Phase 2:
    /// - Plays phase completion sound
    /// - Marks flag
    /// - Starts Phase 3
    /// </summary>
    private void CompletePhase2()
    {
        if (phase2Completed) return;

        Debug.Log("✅ FASE 2 COMPLETATA: Tutte le torri riparate");
        PlayQuestSound(phaseCompleteSound, "phase_complete");

        phase2Completed = true;
        StartPhase3();
    }

    // -----------------------------
    // Phase 3 (Musician)
    // -----------------------------

    /// <summary>
    /// Starts Phase 3:
    /// - Enables musician objective
    /// - Swaps HUD to show only musician objective
    /// - Spawns/binds musician NPC
    /// </summary>
    private void StartPhase3()
    {
        Debug.Log("🎵 FASE 3: Incontro con il Musico");

        var musicianObjective = harmonicTowersQuest.GetObjective("find_musician");
        if (musicianObjective != null)
        {
            musicianObjective.isActive = true;
            UpdateHUDToShowMusicianOnly();
        }

        SpawnMusician();
        UpdateHUDForCurrentQuest();
    }

    /// <summary>
    /// Sets HUD objective visibility to only show the musician objective.
    /// </summary>
    private void UpdateHUDToShowMusicianOnly()
    {
        Debug.Log("🔄 Aggiornamento HUD per mostrare solo obiettivo musicista");
        if (harmonicTowersQuest == null) return;

        var towerObjective = harmonicTowersQuest.GetObjective("fix_towers");
        if (towerObjective != null) towerObjective.isActive = false;

        var musicianObjective = harmonicTowersQuest.GetObjective("find_musician");
        if (musicianObjective != null) musicianObjective.isActive = true;

        UpdateHUDForCurrentQuest();
    }

    /// <summary>
    /// Spawns the musician NPC if needed.
    /// Behavior:
    /// - On load: binds existing NPC and skips respawn
    /// - On gameplay: avoids double respawn if already present
    /// - Plays spawn/appear SFX
    /// </summary>
    private void SpawnMusician()
    {
        // Load path: musician already present.
        if (loadingFromSave && spawnedMusician != null && spawnedMusician.activeSelf)
        {
            musicianSpawned = true;
            Debug.Log("ℹ️ Musicista già presente (da save) - skip respawn, binding ok");
            SetupMusicianDialogue();
            return;
        }

        // Gameplay path: musician already present.
        if (!loadingFromSave && spawnedMusician != null && spawnedMusician.activeSelf)
        {
            musicianSpawned = true;
            Debug.Log("ℹ️ Musicista già presente - non respawnato");
            return;
        }

        // If already spawned by internal flag, do nothing.
        if (musicianSpawned) return;

        // Determine spawn position.
        Vector3 spawnPos = musicianSpawnPoint != null
            ? musicianSpawnPoint.position
            : FindPlayerPosition() + Vector3.forward * 5f;

        if (musicianPrefab != null)
        {
            spawnedMusician = Instantiate(musicianPrefab, spawnPos, Quaternion.identity);
            spawnedMusician.name = "Mysterious_Musician_Quest";

            // Spawn feedback SFX.
            AudioManager.instance.PlaySoundEffect3D("npc_spawn", spawnPos);
            AudioManager.instance.PlaySFX("musician_appear");

            SetupMusicianDialogue();
        }
        else
        {
            Debug.LogError("❌ musicianPrefab non assegnato!");
        }

        musicianSpawned = true;
        Debug.Log("🎵 Mysterious Musician spawned");
    }

    /// <summary>
    /// Hooks musician dialogue end event to trigger Phase 3 completion.
    /// </summary>
    private void SetupMusicianDialogue()
    {
        if (spawnedMusician == null) return;

        var npcDialogue = spawnedMusician.GetComponent<NPCDialogue>();
        if (npcDialogue != null)
        {
            var dialogueManager = FindAnyObjectByType<DialogueManager>();
            if (dialogueManager != null)
            {
                // Avoid duplicates.
                dialogueManager.OnDialogueEnded -= OnMusicianDialogueEnded;
                dialogueManager.OnDialogueEnded += OnMusicianDialogueEnded;
            }
        }
    }

    /// <summary>
    /// Dialogue end callback for musician:
    /// - Completes Phase 3
    /// - Unsubscribes to avoid duplicate completion
    /// </summary>
    private void OnMusicianDialogueEnded(DialogueTree tree)
    {
        Debug.Log("💬 Dialogo con Musico completato");
        CompletePhase3();

        var dialogueManager = FindAnyObjectByType<DialogueManager>();
        if (dialogueManager != null)
        {
            dialogueManager.OnDialogueEnded -= OnMusicianDialogueEnded;
        }
    }

    /// <summary>
    /// Completes Phase 3 and finalizes the quest:
    /// - Plays quest completion SFX
    /// - Plays victory/environment SFX
    /// - Updates objective "find_musician"
    /// - Marks quest completed and advances world after delay
    /// </summary>
    private void CompletePhase3()
    {
        if (phase3Completed) return;

        Debug.Log("✅ FASE 3 COMPLETATA: Parlato con Musico");
        PlayQuestSound(questCompleteSound, "quest_complete");

        AudioManager.instance.PlaySFX("victory_music");
        AudioManager.instance.PlaySFX("environment_harmony");

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.UpdateObjective("harmonic_towers", "find_musician");
        }

        phase3Completed = true;
        questCompleted = true;

        Debug.Log("🎉 QUEST COMPLETATA: Harmonic Towers!");

        // Advance to next world after short delay to let audio/feedback play.
        Invoke(nameof(AdvanceToNextWorld), 3f);
    }

    /// <summary>
    /// Advances the world progression via WorldQuestManager.
    /// </summary>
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

    // -----------------------------
    // Resume Logic (Quest already active)
    // -----------------------------

    /// <summary>
    /// Resume flow when quest is active from save:
    /// - Binds quest reference
    /// - Binds NPCs if present
    /// - Re-enters the correct phase based on objective completion states
    /// - Restores music and HUD
    /// - Applies cheats (if enabled) after delay
    /// </summary>
    private void ResumeQuestFromSave()
    {
        Debug.Log("📋 Resuming Harmonic Towers quest from saved state...");
        loadingFromSave = true;

        harmonicTowersQuest = QuestManager.Instance.GetActiveQuest("harmonic_towers");
        if (harmonicTowersQuest == null)
        {
            Debug.LogError("❌ Cannot resume: harmonic towers quest not found!");

            // Optional fallback: start new quest if autoStart enabled.
            if (autoStartQuest)
            {
                Debug.Log("🔄 Quest non trovata - avvio nuovo");
                bool started = QuestManager.Instance.StartQuest("harmonic_towers");
                if (started)
                {
                    questStarted = true;
                    loadingFromSave = false; // From here it's a new run
                    StartPhase1Directly();
                }
            }
            return;
        }

        // Bind NPCs already present (if save system reinstantiated them).
        CheckAndBindExistingNPCs();

        var talkObjective = harmonicTowersQuest.GetObjective("talk_to_lady");
        var towerObjective = harmonicTowersQuest.GetObjective("fix_towers");
        var musicianObjective = harmonicTowersQuest.GetObjective("find_musician");

        Debug.Log($"📋 Obiettivi - Talk: {talkObjective?.IsCompleted ?? false}, Towers: {towerObjective?.currentProgress ?? 0}/{towerObjective?.targetProgress ?? 0}, Musician: {musicianObjective?.IsCompleted ?? false}");

        // Decide which phase to resume.
        if (musicianObjective != null && musicianObjective.IsCompleted)
        {
            Debug.Log("📋 Resuming from completed quest");
            questCompleted = true;
            phase3Completed = true;
            DeactivateAreaRestriction();
        }
        else if (towerObjective != null && towerObjective.IsCompleted)
        {
            Debug.Log("📋 Resuming from phase 3");
            phase1Completed = true;
            phase2Completed = true;
            fixedTowersCount = towerObjective.currentProgress;

            DeactivateAreaRestriction();
            UpdateHUDToShowMusicianOnly();
            StartPhase3();
        }
        else if (talkObjective != null && talkObjective.IsCompleted)
        {
            Debug.Log("📋 Resuming from phase 2");
            phase1Completed = true;
            fixedTowersCount = towerObjective?.currentProgress ?? 0;

            DeactivateAreaRestriction();
            UpdateHUDToShowTowersOnly();
            StartPhase2();
        }
        else
        {
            Debug.Log("📋 Resuming from phase 1");
            StartPhase1Directly();
        }

        // Ensure music and HUD are consistent with resumed progress.
        UpdateTowerMusicForResume();
        UpdateHUDForCurrentQuest();

        // Apply developer cheats after delay if enabled.
        StartCoroutine(ApplyCheatsOnResume());
    }

    /// <summary>
    /// Delayed cheat application after resume to avoid initialization race conditions.
    /// </summary>
    private IEnumerator ApplyCheatsOnResume()
    {
        yield return new WaitForSeconds(1.5f);
        if (phase1Completed) ApplyDeveloperCheats();
    }

    /// <summary>
    /// Restores the correct music track based on fixedTowersCount when resuming from save.
    /// </summary>
    private void UpdateTowerMusicForResume()
    {
        if (AudioManager.instance == null) return;

        AudioClip musicToPlay = track1;
        if (fixedTowersCount >= 4) musicToPlay = track5;
        else if (fixedTowersCount >= 3) musicToPlay = track4;
        else if (fixedTowersCount >= 2) musicToPlay = track3;
        else if (fixedTowersCount >= 1) musicToPlay = track2;

        if (musicToPlay != null)
        {
            PlayMusicTrackWithFade(musicToPlay);
            Debug.Log($"🎵 Resume: Ripristinata traccia per {fixedTowersCount} torri riparate CON FADE");
        }
    }

    // -----------------------------
    // Quest Registration / Events
    // -----------------------------

    /// <summary>
    /// Registers the quest definition in the QuestManager unless it is already active.
    /// If already active, binds events to the existing quest instance.
    /// </summary>
    private void RegisterQuest()
    {
        if (QuestManager.Instance != null && QuestManager.Instance.IsQuestActive("harmonic_towers"))
        {
            Debug.Log("ℹ️ Harmonic Towers quest already active - skipping registration");

            harmonicTowersQuest = QuestManager.Instance.GetActiveQuest("harmonic_towers");
            if (harmonicTowersQuest != null)
            {
                SetupQuestEvents();
            }
            return;
        }

        // Build quest definition.
        harmonicTowersQuest = new Quest
        {
            questID = "harmonic_towers",
            questName = "Restore the Harmonic Towers",
            questDescription = "Speak with the Lady with Ermine and repair the corrupted Harmonic Towers to restore balance.",
            questType = QuestType.Main,
            prerequisiteQuestIDs = new List<string>(),
            objectives = new List<QuestObjective>
            {
                // Phase 1 objective.
                new QuestObjective
                {
                    objectiveID = "talk_to_lady",
                    description = "Talk to the Lady with Ermine",
                    type = ObjectiveType.Simple,
                    targetProgress = 1,
                    currentProgress = 0,
                    isActive = true
                },
                // Phase 2 objective.
                new QuestObjective
                {
                    objectiveID = "fix_towers",
                    description = "Repair Harmonic Towers",
                    type = ObjectiveType.InteractWithObjects,
                    targetProgress = requiredTowers,
                    currentProgress = 0,
                    isActive = false
                },
                // Phase 3 objective.
                new QuestObjective
                {
                    objectiveID = "find_musician",
                    description = "Find the mysterious Musician",
                    type = ObjectiveType.Simple,
                    targetProgress = 1,
                    currentProgress = 0,
                    isActive = false
                }
            },
            rewards = new QuestRewards
            {
                goldReward = 500,
                characterUnlock = CharacterSlot.None
            }
        };

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.RegisterQuest(harmonicTowersQuest);
            SetupQuestEvents();
            Debug.Log("✅ HarmonicTowersQuest registered successfully");
        }
        else
        {
            Debug.LogError("❌ QuestManager not found during HarmonicTowersQuest registration!");
        }
    }

    /// <summary>
    /// Hooks quest-level events from QuestManager (idempotent).
    /// </summary>
    private void SetupQuestEvents()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnObjectiveCompleted -= OnQuestObjectiveCompleted;
            QuestManager.Instance.OnObjectiveCompleted += OnQuestObjectiveCompleted;
        }
    }

    /// <summary>
    /// Custom dialogue event handler:
    /// Expects eventValue format: "questId:objectiveId:...".
    /// Used here to complete Phase 1 when dialogue triggers QuestUpdate for talk_to_lady.
    /// </summary>
    private void OnDialogueCustomEvent(string eventKey, string eventValue)
    {
        if (eventKey == "QuestUpdate")
        {
            string[] parts = eventValue.Split(':');
            if (parts.Length == 3)
            {
                string questId = parts[0];
                string objectiveId = parts[1];

                if (questId == "harmonic_towers" && objectiveId == "talk_to_lady" &&
                    QuestManager.Instance != null && QuestManager.Instance.IsQuestActive("harmonic_towers"))
                {
                    Debug.Log($"🎯 Custom Event triggered: {eventValue} - Completing Phase 1 direttamente.");
                    CompletePhase1();
                }
            }
        }
    }

    /// <summary>
    /// Receives objective completion notifications from QuestManager (debug/logging only).
    /// </summary>
    private void OnQuestObjectiveCompleted(Quest quest, QuestObjective objective)
    {
        if (quest.questID != "harmonic_towers") return;
        Debug.Log($"🎯 Harmonic Towers objective completed: {objective.description}");
    }

    // -----------------------------
    // HUD Utilities (Reflection-based)
    // -----------------------------

    /// <summary>
    /// Forces HUD refresh using reflection:
    /// - Tries "RefreshHUD" if available
    /// - Otherwise falls back to a delayed update coroutine
    /// </summary>
    private void ForceHUDRefresh()
    {
        Debug.Log("🔄 FORZATURA AGGIORNAMENTO HUD...");

        if (QuestManager.Instance == null)
        {
            Debug.LogError("❌ QuestManager non trovato durante ForceHUDRefresh!");
            return;
        }

        var questHUD = FindObjectOfType<SimpleQuestHUD>();
        if (questHUD == null)
        {
            Debug.LogError("❌ SimpleQuestHUD non trovato nella scena!");
            return;
        }

        harmonicTowersQuest = QuestManager.Instance.GetActiveQuest("harmonic_towers");
        if (harmonicTowersQuest == null)
        {
            Debug.LogWarning("⚠️ Harmonic Towers quest non trovata tra le attive");
            return;
        }

        Debug.Log($"✅ HUD trovato: {questHUD.gameObject.name}");
        Debug.Log($"✅ Quest attiva: {harmonicTowersQuest.questName}");

        var hudType = questHUD.GetType();
        var refreshMethod = hudType.GetMethod("RefreshHUD");
        if (refreshMethod != null)
        {
            refreshMethod.Invoke(questHUD, null);
            Debug.Log("✅ HUD refresh chiamato tramite reflection");
        }
        else
        {
            StartCoroutine(DelayedHUDUpdate());
        }
    }

    /// <summary>
    /// Fallback HUD refresh path if RefreshHUD is not available.
    /// Uses a non-public method (if present) to force HUD quest polling.
    /// </summary>
    private IEnumerator DelayedHUDUpdate()
    {
        yield return new WaitForSeconds(0.5f);

        var questHUD = FindObjectOfType<SimpleQuestHUD>();
        if (questHUD != null)
        {
            var hudType = questHUD.GetType();
            var checkMethod = hudType.GetMethod("CheckForActiveQuestsImmediately",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (checkMethod != null)
            {
                checkMethod.Invoke(questHUD, null);
                Debug.Log("✅ CheckForActiveQuestsImmediately chiamato sull'HUD");
            }
            else
            {
                Debug.LogWarning("⚠️ Metodo CheckForActiveQuestsImmediately non trovato sull'HUD");
            }
        }
    }

    /// <summary>
    /// Updates HUD using "ForceUpdate" if available; otherwise relies on automatic HUD refresh.
    /// </summary>
    private void UpdateHUDForCurrentQuest()
    {
        Debug.Log("🔄 Tentativo aggiornamento HUD...");

        if (QuestManager.Instance == null)
        {
            Debug.LogError("❌ QuestManager non trovato!");
            return;
        }

        harmonicTowersQuest = QuestManager.Instance.GetActiveQuest("harmonic_towers");
        if (harmonicTowersQuest == null)
        {
            Debug.LogError("❌ Impossibile trovare harmonic towers quest!");
            return;
        }

        var questHUD = FindObjectOfType<SimpleQuestHUD>();
        if (questHUD != null)
        {
            Debug.Log($"✅ HUD trovato - Quest: {harmonicTowersQuest.questName}, Stato: {harmonicTowersQuest.status}");

            var hudType = questHUD.GetType();
            var updateMethod = hudType.GetMethod("ForceUpdate");
            if (updateMethod != null)
            {
                updateMethod.Invoke(questHUD, null);
                Debug.Log("✅ HUD aggiornato tramite ForceUpdate");
            }
            else
            {
                Debug.Log("ℹ️ HUD si aggiorna automaticamente - nessun ForceUpdate necessario");
            }
        }
        else
        {
            Debug.LogError("❌ SimpleQuestHUD non trovato nella scena!");
        }
    }

    // -----------------------------
    // Cleanup
    // -----------------------------

    /// <summary>
    /// Unsubscribes all events to prevent memory leaks and double callbacks.
    /// </summary>
    private void OnDestroy()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnObjectiveCompleted -= OnQuestObjectiveCompleted;
        }

        var dialogueManager = FindAnyObjectByType<DialogueManager>();
        if (dialogueManager != null)
        {
            dialogueManager.OnDialogueEnded -= OnLadyDialogueEnded;
            dialogueManager.OnDialogueEnded -= OnMusicianDialogueEnded;
            dialogueManager.OnCustomEventTriggered -= OnDialogueCustomEvent;
        }

        foreach (var tower in towers)
        {
            if (tower != null)
                tower.OnTowerFixed -= OnTowerFixed;
        }
    }

    // -----------------------------
    // Debug / Dev Tools
    // -----------------------------
    // The methods below are developer utilities via ContextMenu to test and force
    // various quest states, spawns, audio and cheat integration.
    // (Left mostly self-explanatory, with logs already providing runtime insight.)

    [ContextMenu("🔧 FORCE Apply Cheats Now")]
    public void ForceApplyCheatsNow()
    {
        Debug.Log("🔧 FORZATURA applicazione cheats...");
        FindAllTowers();
        ApplyDeveloperCheats();
        UpdateHUDForCurrentQuest();
        Debug.Log("🔧 Cheats forzati applicati");
    }

    [ContextMenu("🔧 TEST Cheats Integration")]
    public void TestCheatsIntegration()
    {
        Debug.Log("=== 🔧 TEST CHEATS INTEGRATION ===");
        FindAllTowers();

        if (ballTower != null)
        {
            Debug.Log($"🎯 Ball Tower: {ballTower.IsFixed} - Skip: {skipBallTower}");
            if (skipBallTower && !ballTower.IsFixed) ballTower.ForceFixTower();
        }

        if (codeTower != null)
        {
            Debug.Log($"🎯 Code Tower: {codeTower.IsFixed} - Skip: {skipCodeTower}");
            if (skipCodeTower && !codeTower.IsFixed) codeTower.ForceFixTower();
        }

        if (leverTower != null)
        {
            Debug.Log($"🎯 Lever Tower: {leverTower.IsFixed} - Skip: {skipLeverTower}");
            if (skipLeverTower && !leverTower.IsFixed) leverTower.ForceFixTower();
        }

        if (walkTower != null)
        {
            Debug.Log($"🎯 Walk Tower: {walkTower.IsFixed} - Skip: {skipWalkTower}");
            if (skipWalkTower && !walkTower.IsFixed) walkTower.ForceFixTower();
        }

        Debug.Log($"🎯 Total after cheats: {fixedTowersCount}/{requiredTowers}");
        UpdateHUDForCurrentQuest();
    }

    [ContextMenu("Debug Tower Status")]
    public void DebugTowerStatus()
    {
        Debug.Log("=== 🗼 TOWER STATUS ===");
        Debug.Log($"Ball Tower: {ballTower != null} - Fixed: {ballTower?.IsFixed ?? false} - Skip: {skipBallTower}");
        Debug.Log($"Code Tower: {codeTower != null} - Fixed: {codeTower?.IsFixed ?? false} - Skip: {skipCodeTower}");
        Debug.Log($"Lever Tower: {leverTower != null} - Fixed: {leverTower?.IsFixed ?? false} - Skip: {skipLeverTower}");
        Debug.Log($"Walk Tower: {walkTower != null} - Fixed: {walkTower?.IsFixed ?? false} - Skip: {skipWalkTower}");
        Debug.Log($"Total Fixed: {fixedTowersCount}/{requiredTowers}");
    }

    [ContextMenu("Debug Start Quest")]
    public void DebugStartQuest() => StartHarmonicTowersQuest();

    [ContextMenu("Debug Complete Phase 1")]
    public void DebugCompletePhase1() => CompletePhase1();

    [ContextMenu("Debug Complete Phase 2")]
    public void DebugCompletePhase2()
    {
        fixedTowersCount = requiredTowers;
        CompletePhase2();
    }

    [ContextMenu("Debug Complete Phase 3")]
    public void DebugCompletePhase3() => CompletePhase3();

    [ContextMenu("Debug Force Spawn Lady")]
    public void DebugForceSpawnLady() => SpawnLadyWithErmine();

    [ContextMenu("Debug Force Spawn Musician")]
    public void DebugForceSpawnMusician() => SpawnMusician();

    [ContextMenu("FORCE Complete Lady Dialogue")]
    public void ForceCompleteLadyDialogue()
    {
        Debug.Log("🔧 FORZATURA completamento dialogo Dama");
        CompletePhase1();
    }

    // -----------------------------
    // Music Debug Tools
    // -----------------------------

    [ContextMenu("Test Music Change - Track 2 (FADE)")]
    public void TestMusicChangeTrack2()
    {
        if (track2 != null)
        {
            PlayMusicTrackWithFade(track2);
            Debug.Log("🎵 Test cambio a Track 2 CON FADE eseguito");
        }
        else Debug.LogError("❌ Track2 non assegnata!");
    }

    [ContextMenu("Test Music Change - Track 3 (FADE)")]
    public void TestMusicChangeTrack3()
    {
        if (track3 != null)
        {
            PlayMusicTrackWithFade(track3);
            Debug.Log("🎵 Test cambio a Track 3 CON FADE eseguito");
        }
        else Debug.LogError("❌ Track3 non assegnata!");
    }

    [ContextMenu("Test Music Change - Track 4 (FADE)")]
    public void TestMusicChangeTrack4()
    {
        if (track4 != null)
        {
            PlayMusicTrackWithFade(track4);
            Debug.Log("🎵 Test cambio a Track 4 CON FADE eseguito");
        }
        else Debug.LogError("❌ Track4 non assegnata!");
    }

    [ContextMenu("Test Music Change - Track 5 (FADE)")]
    public void TestMusicChangeTrack5()
    {
        if (track5 != null)
        {
            PlayMusicTrackWithFade(track5);
            Debug.Log("🎵 Test cambio a Track 5 CON FADE eseguito");
        }
        else Debug.LogError("❌ Track5 non assegnata!");
    }

    [ContextMenu("TEST AudioManager Fade Integration")]
    public void TestAudioManagerFadeIntegration()
    {
        Debug.Log("=== 🎵 TEST AUDIOMANAGER FADE INTEGRATION ===");
        if (AudioManager.instance == null)
        {
            Debug.LogError("❌ AudioManager.instance not found!");
            return;
        }

        Debug.Log($"✅ AudioManager found: {AudioManager.instance.gameObject.name}");
        Debug.Log($"✅ Music Source: {AudioManager.instance.musicSource != null}");
        Debug.Log($"✅ Fade Duration: {AudioManager.instance.fadeDuration}s");

        if (track1 != null)
        {
            Debug.Log("🔊 Testing track 1 via AudioManager WITH FADE...");
            AudioManager.instance.PlayMusicWithFade(track1);
        }
        if (track2 != null)
        {
            Debug.Log("🔊 Testing track 2 via AudioManager WITH FADE...");
            AudioManager.instance.PlayMusicWithFade(track2);
        }

        Debug.Log("=== ✅ TEST FADE COMPLETATO ===");
    }

    // -----------------------------
    // Quest SFX Debug Tools
    // -----------------------------

    [ContextMenu("Test Quest Sounds")]
    public void TestQuestSounds()
    {
        Debug.Log("🔊 Testing quest sounds...");
        PlayQuestSound(questStartSound, "quest_start");

        if (towerProgressSound != null)
            AudioManager.instance.PlaySFX(towerProgressSound, questVolume * 0.6f);

        if (phaseCompleteSound != null)
            AudioManager.instance.PlaySFX(phaseCompleteSound, questVolume * 0.8f);

        if (questCompleteSound != null)
            AudioManager.instance.PlaySFX(questCompleteSound, questVolume * 1.2f);
    }

    // -----------------------------
    // Debug Status Dumps
    // -----------------------------

    [ContextMenu("Debug Quest Status")]
    public void DebugQuestStatus()
    {
        Debug.Log("=== 🗼 HARMONIC TOWERS QUEST STATUS ===");
        Debug.Log($"Quest Started: {questStarted}");
        Debug.Log($"Quest Completed: {questCompleted}");
        Debug.Log($"Phase 1 Completed: {phase1Completed}");
        Debug.Log($"Phase 2 Completed: {phase2Completed}");
        Debug.Log($"Phase 3 Completed: {phase3Completed}");
        Debug.Log($"Fixed Towers: {fixedTowersCount}/{requiredTowers}");
        Debug.Log($"Lady Spawned: {spawnedLady != null}");
        Debug.Log($"Musician Spawned: {spawnedMusician != null}");
        Debug.Log($"Auto Start Enabled: {autoStartQuest}");
        Debug.Log($"Area Restriction: {areaRestrictionObject?.name ?? "None"}");
        Debug.Log($"Developer Cheats - Ball: {skipBallTower}, Code: {skipCodeTower}, Lever: {skipLeverTower}, Walk: {skipWalkTower}");

        if (harmonicTowersQuest != null)
        {
            Debug.Log($"Quest Status: {harmonicTowersQuest.status}");
            foreach (var objective in harmonicTowersQuest.objectives)
            {
                Debug.Log($"  - {objective.objectiveID}: {objective.currentProgress}/{objective.targetProgress} (Active: {objective.isActive})");
            }
        }
    }

    [ContextMenu("Debug Music System")]
    public void DebugMusicSystem()
    {
        Debug.Log("=== 🎵 DEBUG MUSIC SYSTEM ===");
        Debug.Log($"AudioManager: {AudioManager.instance != null}");

        if (AudioManager.instance != null && AudioManager.instance.musicSource != null)
        {
            Debug.Log($"Current Music Track: {AudioManager.instance.musicSource.clip?.name ?? "None"}");
            Debug.Log($"Is Playing: {AudioManager.instance.musicSource.isPlaying}");
            Debug.Log($"Volume: {AudioManager.instance.musicSource.volume}");
            Debug.Log($"Is Fading: {AudioManager.instance.IsFading()}");
        }

        Debug.Log($"Track1: {track1?.name ?? "None"}");
        Debug.Log($"Track2: {track2?.name ?? "None"}");
        Debug.Log($"Track3: {track3?.name ?? "None"}");
        Debug.Log($"Track4: {track4?.name ?? "None"}");
        Debug.Log($"Track5: {track5?.name ?? "None"}");
    }

    [ContextMenu("Debug Force HUD Update")]
    public void DebugForceHUDUpdate()
    {
        ForceHUDRefresh();
        Debug.Log("🔧 HUD forzato all'aggiornamento");
    }

    [ContextMenu("DEBUG Find All AudioSources")]
    public void DebugFindAllAudioSources()
    {
        AudioSource[] allSources = FindObjectsOfType<AudioSource>();
        Debug.Log($"=== 🔊 TROVATI {allSources.Length} AUDIO SOURCE ===");

        foreach (AudioSource source in allSources)
        {
            if (source.isPlaying)
                Debug.Log($"🔊 PLAYING: {source.gameObject.name} - Clip: {source.clip?.name ?? "None"} - Volume: {source.volume}");
            else
                Debug.Log($"🔇 STOPPED: {source.gameObject.name}");
        }
    }

    [ContextMenu("Test Area Restriction")]
    public void TestAreaRestriction()
    {
        if (areaRestrictionObject != null)
        {
            bool currentState = areaRestrictionObject.activeSelf;
            areaRestrictionObject.SetActive(!currentState);
            Debug.Log($"🚫 Area restriction toggled: {!currentState}");
        }
        else
        {
            Debug.LogWarning("⚠️ Area restriction object not assigned!");
        }
    }

    [ContextMenu("Force Reactivate Quest")]
    public void ForceReactivateQuest()
    {
        ReactivateAfterLoad(false);
    }

    /// <summary>
    /// Unity editor callback used here to auto-reapply cheats at runtime if flags change.
    /// </summary>
    private void OnValidate()
    {
        if (Application.isPlaying && phase1Completed)
        {
            Debug.Log("🔧 Cheats modificati in runtime - riapplicazione...");
            StartCoroutine(ReapplyCheats());
        }
    }

    /// <summary>
    /// Delayed cheat re-application to prevent interfering with current frame state.
    /// </summary>
    private IEnumerator ReapplyCheats()
    {
        yield return new WaitForSeconds(0.5f);
        ApplyDeveloperCheats();
    }

    // -----------------------------
    // Nested Trigger Component
    // -----------------------------

    /// <summary>
    /// Helper component attached to the Lady NPC to notify the quest when the dialogue completes.
    /// Designed to be lightweight and safe to re-initialize (idempotent).
    /// </summary>
    [System.Serializable]
    public class LadyDialogueCompletionTrigger : MonoBehaviour
    {
        private HarmonicTowersQuest quest;

        /// <summary>
        /// Injects quest reference into the trigger.
        /// </summary>
        public void Initialize(HarmonicTowersQuest questRef)
        {
            quest = questRef;
            Debug.Log("🔧 LadyDialogueCompletionTrigger inizializzato");
        }

        /// <summary>
        /// Called by NPC/dialogue system to notify that the Lady's dialogue is completed.
        /// </summary>
        public void OnDialogueComplete()
        {
            Debug.Log("💬 LadyDialogueComplete chiamato dal trigger");
            if (quest != null) quest.CompleteLadyDialogue();
            else Debug.LogError("❌ Quest reference è null nel trigger!");
        }

        /// <summary>
        /// Manual trigger utility (debug/testing).
        /// </summary>
        public void TriggerCompletion()
        {
            Debug.Log("🎯 TriggerCompletion chiamato");
            OnDialogueComplete();
        }
    }
}
