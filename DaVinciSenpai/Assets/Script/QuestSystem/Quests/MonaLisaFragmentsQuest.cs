// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/MonaLisaFragmentsQuest.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Collections;

/// <summary>
/// Quest controller for "Mona Lisa Fragments".
/// Flow:
/// Phase 1: Talk to first Mona Lisa (spawn Mona_Lisa_Phase1)
/// Phase 2: Collect 6 fragments (IDs 6201-6206) via PlayerInventory
/// Phase 3: Return to second Mona Lisa (spawn Mona_Lisa_Phase2)
/// Completed: Reward + advance world
///
/// Includes:
/// - Save/load resume logic (loadingFromSave)
/// - HUD refresh helpers
/// - AudioManager integration (music with fade + SFX)
/// - Event re-binding / cleanup
/// </summary>
public class MonaLisaFragmentsQuest : MonoBehaviour
{
    // -----------------------------
    // Phase 1 - Mona Lisa (Dialogue)
    // -----------------------------

    [Header("PHASE 1 - First Mona Lisa")]
    [SerializeField] private GameObject monaLisaPrefab1;      // Prefab used for the first Mona Lisa interaction (Phase 1)
    [SerializeField] private Transform monaLisaSpawn1;        // Optional spawn point for Phase 1 Mona Lisa

    // -----------------------------
    // Phase 3 - Mona Lisa (Return)
    // -----------------------------

    [Header("PHASE 3 - Second Mona Lisa")]
    [SerializeField] private GameObject monaLisaPrefab2;      // Prefab used for the second Mona Lisa interaction (Phase 3)
    [SerializeField] private Transform monaLisaSpawn2;        // Optional spawn point for Phase 3 Mona Lisa

    // -----------------------------
    // Fragment Configuration
    // -----------------------------

    [Header("Fragment IDs (6201-6206)")]
    private readonly int[] FRAGMENT_IDS = new int[] { 6201, 6202, 6203, 6204, 6205, 6206 }; // Required collectible fragment item IDs

    // Optional display names for fragments (not currently used in UI here, but useful for logs/UX)
    private readonly string[] FRAGMENT_NAMES = new string[] {
        "Smile of the Lady", "Scholar's Obsidian", "Angel's Carbuncle",
        "Saint's Tear", "Vitruvian Core", "Savior's Heart"
    };

    // -----------------------------
    // Music (per phase)
    // -----------------------------

    [Header("🎵 Music Configuration")]
    [SerializeField] private AudioClip phase1BackgroundMusic; // Music to play during Phase 1
    [SerializeField] private AudioClip phase2BackgroundMusic; // Music to play during Phase 2
    [SerializeField] private AudioClip phase3BackgroundMusic; // Music to play during Phase 3
    [SerializeField] private float musicVolume = 1.0f;        // (Currently unused) Optional master multiplier for music

    // -----------------------------
    // SFX
    // -----------------------------

    [Header("Audio")]
    [SerializeField] private AudioClip monaLisaAppearSound;   // SFX when Mona Lisa appears/spawns
    [SerializeField] private AudioClip fragmentCollectSound;  // SFX when a fragment is collected
    [SerializeField] private AudioClip questCompleteSound;    // SFX when quest completes
    [SerializeField] private float questVolume = 1.0f;        // Volume multiplier for quest-related SFX

    // -----------------------------
    // Auto start & Debug
    // -----------------------------

    [Header("Auto Start")]
    [SerializeField] private bool autoStartQuest = true;      // If true, quest starts automatically when not active

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;     // Toggle debug logging for this quest controller

    // -----------------------------
    // Runtime State
    // -----------------------------

    private Quest monaLisaQuest;                              // Quest definition/instance stored in QuestManager
    private HashSet<int> collectedFragments = new HashSet<int>(); // Tracks collected fragment IDs (runtime cache)
    private GameObject currentMonaLisa;                       // Currently spawned Mona Lisa GameObject (phase-dependent)

    // Internal phase state machine
    private enum QuestPhase { NotStarted, Phase1, Phase2, Phase3, Completed }
    private QuestPhase currentPhase = QuestPhase.NotStarted;

    private bool questStarted = false;                        // Prevents multiple starts
    private bool loadingFromSave = false;                     // True when resuming after a save load

    // -----------------------------
    // Logging helpers
    // -----------------------------

    /// <summary>
    /// Debug log with quest prefix (only if enableDebugLogs is true).
    /// </summary>
    private void Log(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"🖼️ {message}");
        }
    }

    /// <summary>
    /// Error log with quest prefix.
    /// </summary>
    private void LogError(string message)
    {
        Debug.LogError($"❌ {message}");
    }

    // -----------------------------
    // Save helper
    // -----------------------------

    /// <summary>
    /// Marks quest-spawned NPCs as "do not save in world state" if your save system supports it.
    /// This avoids duplicating runtime quest spawns when reloading.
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

    // -----------------------------
    // Unity lifecycle
    // -----------------------------

    /// <summary>
    /// Entry point: starts initialization coroutine (waits for QuestManager and registers quest).
    /// </summary>
    private void Start()
    {
        Log("Mona Lisa Fragments Quest Start");
        StartCoroutine(InitializeQuest());
    }

    /// <summary>
    /// Waits for QuestManager to be available, registers quest, then auto-starts or resumes.
    /// </summary>
    private IEnumerator InitializeQuest()
    {
        // Small delay to let singleton systems initialize (scene load ordering safety).
        yield return new WaitForSeconds(1f);

        while (QuestManager.Instance == null)
        {
            Log("⏳ In attesa di QuestManager...");
            yield return new WaitForSeconds(0.1f);
        }

        RegisterQuest();

        if (autoStartQuest)
        {
            if (!QuestManager.Instance.IsQuestActive("mona_lisa_fragments"))
            {
                Log("Starting fresh Mona Lisa quest");
                questStarted = true;
                StartPhase1();
            }
            else
            {
                Log("Mona Lisa quest already active - resuming");
                questStarted = true;
                ResumeQuestFromSave();
            }
        }
    }

    // -----------------------------
    // Audio initialization + playback
    // -----------------------------

    /// <summary>
    /// Ensures AudioManager is available, removes any local AudioSource to avoid conflicts.
    /// </summary>
    private IEnumerator InitializeAudioManager()
    {
        Log("🎵 Initializing AudioManager connection for Mona Lisa...");
        float timeout = 5f;
        float timer = 0f;

        while (AudioManager.instance == null && timer < timeout)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (AudioManager.instance == null)
        {
            LogError("AudioManager.instance not found after timeout!");
            yield break;
        }

        Log($"✅ AudioManager connected: {AudioManager.instance.gameObject.name}");

        // Defensive: keep audio centralized inside AudioManager.
        AudioSource localSource = GetComponent<AudioSource>();
        if (localSource != null)
        {
            LogError("TROVATO AudioSource LOCALE su MonaLisaFragmentsQuest - RIMUOVO!");
            DestroyImmediate(localSource);
        }
    }

    /// <summary>
    /// Plays a music track through AudioManager with fade, avoiding restarting the same clip.
    /// Includes fallback search for AudioManager if singleton is missing.
    /// </summary>
    private void PlayQuestMusic(AudioClip musicClip)
    {
        if (musicClip == null)
        {
            Log($"⚠️ Music clip is null - cannot play");
            return;
        }

        if (AudioManager.instance != null)
        {
            // Skip if already playing the same clip.
            if (AudioManager.instance.musicSource != null &&
                AudioManager.instance.musicSource.clip == musicClip &&
                AudioManager.instance.musicSource.isPlaying)
            {
                Log($"🎵 Music {musicClip.name} already playing - no change needed");
                return;
            }

            Log($"🎵 Requesting AudioManager to play with fade: {musicClip.name}");
            AudioManager.instance.PlayMusicWithFade(musicClip);
        }
        else
        {
            // Fallback path: try to find AudioManager in scene.
            LogError($"❌ AudioManager.instance not found! Cannot play: {musicClip.name}");
            AudioManager fallbackManager = FindObjectOfType<AudioManager>();
            if (fallbackManager != null)
            {
                Log($"🔧 Found fallback AudioManager: {fallbackManager.gameObject.name}");
                fallbackManager.PlayMusicWithFade(musicClip);
            }
            else
            {
                LogError($"❌ No AudioManager found in scene! Audio will not play.");
            }
        }
    }

    /// <summary>
    /// Centralized quest SFX helper:
    /// - Uses the provided AudioClip if not null
    /// - Otherwise falls back to a string-based SFX key
    /// </summary>
    private void PlayQuestSound(AudioClip specificClip, string fallbackSound)
    {
        if (specificClip != null)
        {
            AudioManager.instance.PlaySFX(specificClip, questVolume);
            Log($"🔊 Playing quest sound: {specificClip.name}");
        }
        else if (!string.IsNullOrEmpty(fallbackSound))
        {
            AudioManager.instance.PlaySFX(fallbackSound);
            Log($"🔊 Playing fallback quest sound: {fallbackSound}");
        }
    }

    // -----------------------------
    // Quest registration
    // -----------------------------

    /// <summary>
    /// Registers the quest if not active.
    /// If already active, fetches the active quest instance and binds events + HUD.
    /// </summary>
    private void RegisterQuest()
    {
        if (QuestManager.Instance != null && QuestManager.Instance.IsQuestActive("mona_lisa_fragments"))
        {
            Log("ℹ️ Mona Lisa quest already active - skipping registration");
            monaLisaQuest = QuestManager.Instance.GetActiveQuest("mona_lisa_fragments");
            SetupQuestEvents();
            StartCoroutine(DelayedHUDInit());
            return;
        }

        // Create quest definition.
        monaLisaQuest = new Quest
        {
            questID = "mona_lisa_fragments",
            questName = "The Fragments of Purity",
            questDescription = "Mona Lisa needs 6 alchemical fragments to perform the Vision of Tarot and reveal Leonardo's location.",
            questType = QuestType.Collection,
            prerequisiteQuestIDs = new List<string>(),
            objectives = new List<QuestObjective>
            {
                // Phase 1: talk to Mona Lisa.
                new QuestObjective
                {
                    objectiveID = "talk_mona_lisa",
                    description = "Talk to Mona Lisa",
                    type = ObjectiveType.Simple,
                    targetProgress = 1,
                    currentProgress = 0,
                    isActive = true
                },

                // Phase 2: collect fragments.
                new QuestObjective
                {
                    objectiveID = "collect_fragments",
                    description = "Collect Alchemical Fragments",
                    type = ObjectiveType.CollectItems,
                    targetProgress = 6,
                    currentProgress = 0,
                    isActive = false
                },

                // Phase 3: return to Mona Lisa.
                new QuestObjective
                {
                    objectiveID = "return_to_mona_lisa",
                    description = "Return to Mona Lisa with all fragments",
                    type = ObjectiveType.Simple,
                    targetProgress = 1,
                    currentProgress = 0,
                    isActive = false
                }
            },
            rewards = new QuestRewards
            {
                goldReward = 1000,
                characterUnlock = CharacterSlot.Monna_Lisa
            }
        };

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.RegisterQuest(monaLisaQuest);
            SetupQuestEvents();
            Log("✅ MonaLisaFragmentsQuest registered successfully");
            StartCoroutine(DelayedHUDInit());
        }
        else
        {
            // Defensive retry (QuestManager is expected to exist here, but handle edge cases).
            LogError("QuestManager not found during MonaLisaFragmentsQuest registration!");
            Invoke(nameof(RegisterQuest), 0.5f);
        }
    }

    /// <summary>
    /// Delayed HUD initialization to allow HUD scripts to initialize first.
    /// </summary>
    private IEnumerator DelayedHUDInit()
    {
        yield return new WaitForSeconds(0.3f);
        ForceHUDRefresh();
    }

    /// <summary>
    /// Binds QuestManager events relevant to this quest.
    /// </summary>
    private void SetupQuestEvents()
    {
        if (QuestManager.Instance != null)
        {
            // NOTE: This adds without removing first. Consider removing then adding to avoid duplicates on reload.
            QuestManager.Instance.OnObjectiveCompleted += OnFragmentObjectiveCompleted;
        }
    }

    // -----------------------------
    // HUD utilities
    // -----------------------------

    /// <summary>
    /// Forces the HUD to refresh the active quest list / current quest display.
    /// Uses reflection to call RefreshHUD if available, otherwise falls back to internal check.
    /// </summary>
    private void ForceHUDRefresh()
    {
        Log("🔄 FORZATURA AGGIORNAMENTO HUD...");

        if (QuestManager.Instance == null)
        {
            LogError("QuestManager non trovato durante ForceHUDRefresh!");
            return;
        }

        var questHUD = FindObjectOfType<SimpleQuestHUD>();
        if (questHUD == null)
        {
            LogError("SimpleQuestHUD non trovato nella scena!");
            return;
        }

        monaLisaQuest = QuestManager.Instance.GetActiveQuest("mona_lisa_fragments");
        if (monaLisaQuest == null)
        {
            Log("⚠️ Mona Lisa quest non trovata tra le attive");
            return;
        }

        Log($"✅ HUD trovato: {questHUD.gameObject.name}");
        Log($"✅ Quest attiva: {monaLisaQuest.questName}");

        var hudType = questHUD.GetType();
        var refreshMethod = hudType.GetMethod("RefreshHUD");
        if (refreshMethod != null)
        {
            refreshMethod.Invoke(questHUD, null);
            Log("✅ HUD refresh chiamato tramite reflection");
        }
        else
        {
            StartCoroutine(DelayedHUDUpdate());
        }
    }

    /// <summary>
    /// Fallback HUD update if RefreshHUD is not exposed.
    /// Attempts to call a non-public method that forces the HUD to re-check active quests.
    /// </summary>
    private IEnumerator DelayedHUDUpdate()
    {
        yield return new WaitForSeconds(0.5f);

        var questHUD = FindObjectOfType<SimpleQuestHUD>();
        if (questHUD != null)
        {
            var hudType = questHUD.GetType();
            var checkMethod = hudType.GetMethod(
                "CheckForActiveQuestsImmediately",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );

            if (checkMethod != null)
            {
                checkMethod.Invoke(questHUD, null);
                Log("✅ CheckForActiveQuestsImmediately chiamato sull'HUD");
            }
        }
    }

    /// <summary>
    /// Updates HUD for the current quest by calling ForceUpdate if present.
    /// </summary>
    private void UpdateHUDForCurrentQuest()
    {
        Log("🔄 Aggiornamento HUD...");

        if (QuestManager.Instance == null)
        {
            LogError("QuestManager non trovato!");
            return;
        }

        monaLisaQuest = QuestManager.Instance.GetActiveQuest("mona_lisa_fragments");
        if (monaLisaQuest == null)
        {
            LogError("Impossibile trovare mona lisa quest!");
            return;
        }

        var questHUD = FindObjectOfType<SimpleQuestHUD>();
        if (questHUD != null)
        {
            Log($"✅ HUD trovato - Quest: {monaLisaQuest.questName}, Stato: {monaLisaQuest.status}");

            var hudType = questHUD.GetType();
            var updateMethod = hudType.GetMethod("ForceUpdate");
            if (updateMethod != null)
            {
                updateMethod.Invoke(questHUD, null);
                Log("✅ HUD aggiornato tramite ForceUpdate");
            }
        }
        else
        {
            LogError("SimpleQuestHUD non trovato nella scena!");
        }
    }

    // -----------------------------
    // Save/Load reactivation
    // -----------------------------

    /// <summary>
    /// Rebinds everything after load:
    /// - restores phase from objectives
    /// - rebinds listeners
    /// - re-checks inventory fragments
    /// - reuses NPCs already spawned by save system (if any)
    /// - resumes correct phase start logic
    /// </summary>
    public void ReactivateAfterLoad(bool fromSave = false)
    {
        Log($"🔄 MonaLisaFragmentsQuest: ReactivateAfterLoad chiamato (fromSave: {fromSave})");
        loadingFromSave = fromSave;

        monaLisaQuest = QuestManager.Instance.GetActiveQuest("mona_lisa_fragments");
        if (monaLisaQuest != null && monaLisaQuest.status == QuestStatus.Active)
        {
            Log("🔄 Ripristino stato Mona Lisa...");

            RestoreObjectiveStates();
            ReactivateAllEventListeners();
            RestoreCollectedFragments();

            // Bind already-present NPCs if save system reinstantiates them.
            if (loadingFromSave)
            {
                CheckAndSkipExistingNPCs();
            }

            // Resume from correct phase.
            if (currentPhase == QuestPhase.Completed)
            {
                Log("🔄 Quest già completata");
            }
            else if (currentPhase == QuestPhase.Phase3)
            {
                Log("🔄 Riprendo dalla Fase 3");
                StartPhase3();
            }
            else if (currentPhase == QuestPhase.Phase2)
            {
                Log("🔄 Riprendo dalla Fase 2");
                StartPhase2();
            }
            else if (currentPhase == QuestPhase.Phase1)
            {
                Log("🔄 Riprendo dalla Fase 1");
                StartPhase1();
            }

            Log("✅ MonaLisaFragmentsQuest riattivata");
        }
    }

    /// <summary>
    /// On save-load: tries to find Mona Lisa NPCs already present in scene by name
    /// and re-attaches dialogue ended handlers.
    /// </summary>
    private void CheckAndSkipExistingNPCs()
    {
        Log("🔍 [MONA LISA] Verifico NPC già presenti nella scena...");

        // Phase 1 Mona Lisa instance.
        GameObject existingMonaLisa1 = GameObject.Find("Mona_Lisa_Phase1");
        if (existingMonaLisa1 != null)
        {
            currentMonaLisa = existingMonaLisa1;
            Log("✅ Mona Lisa Phase 1 già presente - non respawnata");

            // If NPCDialogue exists, we bind dialogue-end event.
            var npcDialogue = currentMonaLisa.GetComponent<NPCDialogue>();
            if (npcDialogue != null && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OnDialogueEnded += OnFirstMonaLisaDialogueEnded;
            }
        }

        // Phase 2 (actually Phase 3 return) Mona Lisa instance.
        GameObject existingMonaLisa2 = GameObject.Find("Mona_Lisa_Phase2");
        if (existingMonaLisa2 != null)
        {
            currentMonaLisa = existingMonaLisa2;
            Log("✅ Mona Lisa Phase 2 già presente - non respawnata");

            var npcDialogue = currentMonaLisa.GetComponent<NPCDialogue>();
            if (npcDialogue != null && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OnDialogueEnded += OnSecondMonaLisaDialogueEnded;
            }
        }
    }

    /// <summary>
    /// Reconstructs currentPhase from objective completion flags.
    /// </summary>
    private void RestoreObjectiveStates()
    {
        if (monaLisaQuest == null) return;

        foreach (var objective in monaLisaQuest.objectives)
        {
            switch (objective.objectiveID)
            {
                case "talk_mona_lisa":
                    if (objective.IsCompleted) currentPhase = QuestPhase.Phase2;
                    break;

                case "collect_fragments":
                    if (objective.IsCompleted) currentPhase = QuestPhase.Phase3;
                    break;

                case "return_to_mona_lisa":
                    if (objective.IsCompleted) currentPhase = QuestPhase.Completed;
                    break;
            }
        }

        // If nothing was set, infer phase based on talk objective.
        if (currentPhase == QuestPhase.NotStarted)
        {
            var talkObjective = monaLisaQuest.GetObjective("talk_mona_lisa");
            if (talkObjective != null && talkObjective.IsCompleted)
                currentPhase = QuestPhase.Phase2;
            else
                currentPhase = QuestPhase.Phase1;
        }

        Log($"📊 Fase corrente ripristinata: {currentPhase}");
    }

    /// <summary>
    /// Restores collectedFragments cache by scanning PlayerInventory for required IDs.
    /// </summary>
    private void RestoreCollectedFragments()
    {
        collectedFragments.Clear();

        if (PlayerInventory.Instance != null)
        {
            foreach (int fragmentID in FRAGMENT_IDS)
            {
                if (PlayerInventory.Instance.HasItem(fragmentID))
                {
                    collectedFragments.Add(fragmentID);
                    Log($"💎 Fragment {fragmentID} trovato nell'inventario");
                }
            }
        }

        Log($"📊 Frammenti ripristinati: {collectedFragments.Count}/6");
    }

    // -----------------------------
    // Phase 1
    // -----------------------------

    /// <summary>
    /// Phase 1 start:
    /// - Sets phase
    /// - Plays Phase 1 music
    /// - Activates Phase 1 objective only
    /// - Ensures quest is active (StartQuest fallback if needed)
    /// - Spawns Mona Lisa 1 and binds dialogue completion
    /// - Updates HUD
    /// </summary>
    private void StartPhase1()
    {
        currentPhase = QuestPhase.Phase1;
        Log("🖼️ FASE 1: Talk to Mona Lisa");

        StartCoroutine(PlayPhase1Music());
        UpdateObjectiveActivation();

        // Ensure quest is active; if StartQuest fails, force-add into activeQuests via reflection.
        if (QuestManager.Instance != null && !QuestManager.Instance.IsQuestActive("mona_lisa_fragments"))
        {
            bool started = QuestManager.Instance.StartQuest("mona_lisa_fragments");
            Log($"🎯 Quest start result: {started}");

            if (!started)
            {
                monaLisaQuest.status = QuestStatus.Active;
                monaLisaQuest.startTime = Time.time;

                var activeQuestsField = typeof(QuestManager).GetField(
                    "activeQuests",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
                );

                if (activeQuestsField != null)
                {
                    var activeQuests = (List<Quest>)activeQuestsField.GetValue(QuestManager.Instance);
                    activeQuests.Add(monaLisaQuest);
                }

                QuestManager.Instance.OnQuestStarted?.Invoke(monaLisaQuest);
                Log("✅ Quest forzata attiva");
            }
        }

        SpawnMonaLisa1();

        // Mona Lisa appear SFX.
        if (monaLisaAppearSound != null && AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX(monaLisaAppearSound, questVolume);
        }

        UpdateHUDForCurrentQuest();
    }

    /// <summary>
    /// Plays Phase 1 music after ensuring AudioManager is initialized.
    /// </summary>
    private IEnumerator PlayPhase1Music()
    {
        yield return StartCoroutine(InitializeAudioManager());

        if (phase1BackgroundMusic != null)
            PlayQuestMusic(phase1BackgroundMusic);
        else
            Log("⚠️ Phase 1 background music not assigned!");
    }

    /// <summary>
    /// External/manual start hook.
    /// </summary>
    public void StartMonaLisaQuest()
    {
        Log("🖼️ StartMonaLisaQuest chiamato - Forzando avvio");
        StartPhase1();
    }

    /// <summary>
    /// Sets which objective is active based on currentPhase:
    /// - Phase1: talk_mona_lisa
    /// - Phase2: collect_fragments
    /// - Phase3: return_to_mona_lisa
    /// </summary>
    private void UpdateObjectiveActivation()
    {
        if (monaLisaQuest == null) return;

        Log($"🎯 Aggiornamento attivazione obiettivi per fase: {currentPhase}");

        foreach (var objective in monaLisaQuest.objectives)
        {
            bool shouldBeActive = false;

            switch (objective.objectiveID)
            {
                case "talk_mona_lisa":
                    shouldBeActive = (currentPhase == QuestPhase.Phase1);
                    break;

                case "collect_fragments":
                    shouldBeActive = (currentPhase == QuestPhase.Phase2);
                    break;

                case "return_to_mona_lisa":
                    shouldBeActive = (currentPhase == QuestPhase.Phase3);
                    break;
            }

            if (objective.isActive != shouldBeActive)
            {
                objective.isActive = shouldBeActive;
                Log($"  - {objective.objectiveID}: {(shouldBeActive ? "ATTIVATO" : "DISATTIVATO")}");
            }
        }
    }

    /// <summary>
    /// Spawns Phase 1 Mona Lisa (Mona_Lisa_Phase1) and binds dialogue completion callback.
    /// If NPCDialogue or DialogueManager are missing, phase completion is forced after a delay.
    /// </summary>
    private void SpawnMonaLisa1()
    {
        // On load: if Phase1 Mona is already present, don't respawn.
        if (loadingFromSave && currentMonaLisa != null && currentMonaLisa.activeSelf &&
            currentMonaLisa.name == "Mona_Lisa_Phase1")
        {
            Log("ℹ️ Mona Lisa Phase 1 già spawnata da salvataggio - skip");
            return;
        }

        // Replace any previously spawned Mona Lisa instance.
        if (currentMonaLisa != null)
        {
            Destroy(currentMonaLisa);
        }

        // Spawn near player if spawn point is missing.
        Vector3 spawnPos = monaLisaSpawn1 != null
            ? monaLisaSpawn1.position
            : GetPlayerPosition() + Vector3.forward * 5f;

        currentMonaLisa = Instantiate(monaLisaPrefab1, spawnPos, Quaternion.identity);
        currentMonaLisa.name = "Mona_Lisa_Phase1";
        MarkAsQuestSpawnedNoWorldSave(currentMonaLisa); // ✅ FLAG

        // Bind dialogue completion.
        var npcDialogue = currentMonaLisa.GetComponent<NPCDialogue>();
        if (npcDialogue != null && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded += OnFirstMonaLisaDialogueEnded;
            Log("✅ Mona Lisa Phase 1 dialogue configured");
        }
        else
        {
            // Fail-safe: if dialogue systems aren't present, auto-complete Phase 1.
            Log("⚠️ NPCDialogue or DialogueManager not found - forcing completion");
            Invoke(nameof(CompletePhase1), 1f);
        }

        Log($"🖼️ Mona Lisa Phase 1 spawned at {spawnPos}");
    }

    /// <summary>
    /// Dialogue-end callback for Phase 1 Mona Lisa.
    /// Unsubscribes itself and completes Phase 1.
    /// </summary>
    private void OnFirstMonaLisaDialogueEnded(DialogueTree tree)
    {
        if (currentPhase != QuestPhase.Phase1) return;

        Log("💬 First Mona Lisa dialogue completed");
        DialogueManager.Instance.OnDialogueEnded -= OnFirstMonaLisaDialogueEnded;
        CompletePhase1();
    }

    /// <summary>
    /// Completes Phase 1:
    /// - Updates objective talk_mona_lisa
    /// - Destroys Phase 1 Mona Lisa instance
    /// - Moves to Phase 2, updates objectives, plays Phase 2 music, starts Phase 2
    /// </summary>
    private void CompletePhase1()
    {
        if (currentPhase != QuestPhase.Phase1) return;

        Log("✅ FASE 1 COMPLETATA: Parlato con Mona Lisa");

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.UpdateObjective("mona_lisa_fragments", "talk_mona_lisa");
        }

        // Clean up Phase 1 NPC.
        if (currentMonaLisa != null)
        {
            Destroy(currentMonaLisa);
            currentMonaLisa = null;
        }

        currentPhase = QuestPhase.Phase2;
        UpdateObjectiveActivation();

        StartCoroutine(PlayPhase2Music());
        UpdateHUDForCurrentQuest();

        StartPhase2();
    }

    /// <summary>
    /// Plays Phase 2 music with a short delay (lets phase transition settle).
    /// </summary>
    private IEnumerator PlayPhase2Music()
    {
        yield return new WaitForSeconds(0.5f);

        if (phase2BackgroundMusic != null)
            PlayQuestMusic(phase2BackgroundMusic);
        else
            Log("⚠️ Phase 2 background music not assigned!");
    }

    // -----------------------------
    // Phase 2
    // -----------------------------

    /// <summary>
    /// Phase 2 start:
    /// - Binds to PlayerInventory events
    /// - Checks inventory for already-owned fragments
    /// - Updates progress objective
    /// </summary>
    private void StartPhase2()
    {
        currentPhase = QuestPhase.Phase2;
        Log("💎 FASE 2: Collect 6 Alchemical Fragments");

        UpdateObjectiveActivation();

        if (PlayerInventory.Instance != null)
        {
            // Ensure no duplicate subscriptions.
            PlayerInventory.OnItemAdded -= OnItemAddedToInventory;
            PlayerInventory.OnInventoryChanged -= OnInventoryChanged;

            PlayerInventory.OnItemAdded += OnItemAddedToInventory;
            PlayerInventory.OnInventoryChanged += OnInventoryChanged;

            CheckExistingFragments();
        }
        else
        {
            LogError("PlayerInventory.Instance non trovato!");
        }

        UpdateHUDForCurrentQuest();
    }

    /// <summary>
    /// Scans the inventory for all required fragment IDs and updates progress.
    /// If all fragments already exist, moves directly to Phase 3.
    /// </summary>
    private void CheckExistingFragments()
    {
        collectedFragments.Clear();

        if (PlayerInventory.Instance == null)
        {
            LogError("PlayerInventory.Instance è null!");
            return;
        }

        Log($"🔍 Controllo frammenti nell'inventario ({PlayerInventory.Instance.items.Count} oggetti totali)");

        foreach (int fragmentID in FRAGMENT_IDS)
        {
            bool hasItem = PlayerInventory.Instance.HasItem(fragmentID);
            if (hasItem)
            {
                collectedFragments.Add(fragmentID);
                Log($"💎 Fragment {fragmentID} già presente nell'inventario");
            }
            else
            {
                Log($"❌ Fragment {fragmentID} NON trovato nell'inventario");
            }
        }

        UpdateFragmentProgress();
        Log($"📊 Frammenti totali trovati: {collectedFragments.Count}/6");

        if (collectedFragments.Count >= 6)
        {
            Log("🎉 TUTTI i frammenti sono già stati raccolti!");
            StartPhase3();
        }
    }

    /// <summary>
    /// Inventory callback when a single item is added.
    /// </summary>
    private void OnItemAddedToInventory(InventoryItem item)
    {
        if (currentPhase != QuestPhase.Phase2) return;

        Log($"📦 Oggetto aggiunto all'inventario: {item?.itemName} (ID: {item?.itemID})");
        CheckIfFragmentCollected(item.itemID);
    }

    /// <summary>
    /// Inventory callback when inventory changes (bulk changes, removals, loads, etc).
    /// </summary>
    private void OnInventoryChanged()
    {
        if (currentPhase != QuestPhase.Phase2) return;

        Log("🔄 Inventario modificato - ricontrollo frammenti");
        CheckExistingFragments();
    }

    /// <summary>
    /// Validates if an item is a fragment and updates collection state.
    /// Triggers Phase 3 when all fragments are collected.
    /// </summary>
    private void CheckIfFragmentCollected(int itemID)
    {
        if (!IsFragmentItem(itemID))
        {
            Log($"❌ Oggetto {itemID} non è un frammento");
            return;
        }

        Log($"🔍 Frammento rilevato: {itemID}");

        if (!collectedFragments.Contains(itemID))
        {
            collectedFragments.Add(itemID);
            Log($"✅ NUOVO frammento aggiunto! Totale: {collectedFragments.Count}/6");

            UpdateFragmentProgress();

            // Fragment collected SFX.
            if (fragmentCollectSound != null && AudioManager.instance != null)
            {
                AudioManager.instance.PlaySFX(fragmentCollectSound, questVolume * 0.8f);
            }

            if (collectedFragments.Count >= 6)
            {
                Log("🎉 TUTTI i 6 frammenti sono stati raccolti!");
                StartPhase3();
            }
        }
        else
        {
            Log($"ℹ️ Frammento {itemID} già registrato");
        }
    }

    /// <summary>
    /// Returns true if the provided item ID is part of the fragment list.
    /// </summary>
    private bool IsFragmentItem(int itemID)
    {
        bool isFragment = System.Array.IndexOf(FRAGMENT_IDS, itemID) >= 0;
        Log($"Verifica se {itemID} è frammento: {isFragment}");
        return isFragment;
    }

    /// <summary>
    /// Updates the objective progress in QuestManager and refreshes HUD.
    /// Also manually fires OnObjectiveUpdated for systems that rely on it.
    /// </summary>
    private void UpdateFragmentProgress()
    {
        Log($"🔄 Aggiornamento progresso frammenti: {collectedFragments.Count}/6");

        if (QuestManager.Instance == null)
        {
            LogError("QuestManager.Instance è null!");
            return;
        }

        // Update objective progress through QuestManager API.
        QuestManager.Instance.UpdateObjective("mona_lisa_fragments", "collect_fragments", collectedFragments.Count);

        // Ensure objective fields are consistent (description + progress) and notify.
        var quest = QuestManager.Instance.GetActiveQuest("mona_lisa_fragments");
        if (quest != null)
        {
            var objective = quest.GetObjective("collect_fragments");
            if (objective != null)
            {
                objective.description = $"Collect Alchemical Fragments ";
                objective.currentProgress = collectedFragments.Count;

                Log($"📊 Obiettivo aggiornato: {objective.description}");
                QuestManager.Instance.OnObjectiveUpdated?.Invoke(quest, objective);
            }
        }

        UpdateHUDForCurrentQuest();
    }

    // -----------------------------
    // Phase 3
    // -----------------------------

    /// <summary>
    /// Phase 3 start:
    /// - Plays Phase 3 music
    /// - Activates return objective
    /// - Spawns Phase 2 Mona Lisa NPC (named Mona_Lisa_Phase2)
    /// </summary>
    private void StartPhase3()
    {
        currentPhase = QuestPhase.Phase3;
        Log("✨ FASE 3: All fragments collected! Return to Mona Lisa");

        StartCoroutine(PlayPhase3Music());
        UpdateObjectiveActivation();
        SpawnMonaLisa2();
        UpdateHUDForCurrentQuest();
    }

    /// <summary>
    /// Plays Phase 3 music with a short delay.
    /// </summary>
    private IEnumerator PlayPhase3Music()
    {
        yield return new WaitForSeconds(0.5f);

        if (phase3BackgroundMusic != null)
            PlayQuestMusic(phase3BackgroundMusic);
        else
            Log("⚠️ Phase 3 background music not assigned!");
    }

    /// <summary>
    /// Spawns Phase 3 Mona Lisa (Mona_Lisa_Phase2) and binds dialogue completion callback.
    /// On load: if already present, rebind the callback without respawning.
    /// </summary>
    private void SpawnMonaLisa2()
    {
        // On load: if already present, just rebind dialogue completion.
        if (loadingFromSave && currentMonaLisa != null && currentMonaLisa.activeSelf &&
            currentMonaLisa.name == "Mona_Lisa_Phase2")
        {
            Log("ℹ️ Mona Lisa Phase 2 già spawnata da salvataggio - skip");

            var npcDialogueExisting = currentMonaLisa.GetComponent<NPCDialogue>();
            if (npcDialogueExisting != null && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OnDialogueEnded += OnSecondMonaLisaDialogueEnded;
                Log("✅ Mona Lisa Phase 2 dialogue reconfigured");
            }
            return;
        }

        // Replace any previous Mona Lisa instance.
        if (currentMonaLisa != null)
        {
            Destroy(currentMonaLisa);
        }

        Vector3 spawnPos = monaLisaSpawn2 != null
            ? monaLisaSpawn2.position
            : GetPlayerPosition() + Vector3.forward * 5f;

        currentMonaLisa = Instantiate(monaLisaPrefab2, spawnPos, Quaternion.identity);
        currentMonaLisa.name = "Mona_Lisa_Phase2";
        MarkAsQuestSpawnedNoWorldSave(currentMonaLisa); // ✅ FLAG

        // Bind dialogue completion.
        var npcDialogue = currentMonaLisa.GetComponent<NPCDialogue>();
        if (npcDialogue != null && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded += OnSecondMonaLisaDialogueEnded;
            Log("✅ Mona Lisa Phase 2 dialogue configured");
        }
        else
        {
            Log("⚠️ NPCDialogue or DialogueManager not found for Phase 2");
        }

        // Mona Lisa appear SFX.
        if (monaLisaAppearSound != null && AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX(monaLisaAppearSound, questVolume);
        }

        Log($"🖼️ Mona Lisa Phase 2 spawned at {spawnPos}");
    }

    /// <summary>
    /// Dialogue-end callback for Phase 3 Mona Lisa.
    /// Unsubscribes itself and completes the quest.
    /// </summary>
    private void OnSecondMonaLisaDialogueEnded(DialogueTree tree)
    {
        if (currentPhase != QuestPhase.Phase3) return;

        Log("💬 Second Mona Lisa dialogue completed");
        DialogueManager.Instance.OnDialogueEnded -= OnSecondMonaLisaDialogueEnded;
        CompleteQuest();
    }

    // -----------------------------
    // Completion
    // -----------------------------

    /// <summary>
    /// Final quest completion:
    /// - Updates "return_to_mona_lisa" objective
    /// - Completes quest in QuestManager
    /// - Plays completion SFX
    /// - Destroys Mona Lisa instance
    /// - Advances to next world after delay
    /// </summary>
    private void CompleteQuest()
    {
        currentPhase = QuestPhase.Completed;
        Log("🎉 QUEST COMPLETATA: Mona Lisa Fragments!");

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.UpdateObjective("mona_lisa_fragments", "return_to_mona_lisa");
            QuestManager.Instance.CompleteQuest("mona_lisa_fragments");
        }

        if (questCompleteSound != null && AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX(questCompleteSound, questVolume * 1.2f);
        }

        if (currentMonaLisa != null)
        {
            Destroy(currentMonaLisa);
            currentMonaLisa = null;
        }

        // Allow audio to play before changing world.
        Invoke(nameof(AdvanceToNextWorld), 3f);
    }

    /// <summary>
    /// Requests WorldQuestManager to advance to the next world.
    /// </summary>
    private void AdvanceToNextWorld()
    {
        if (WorldQuestManager.Instance != null)
        {
            WorldQuestManager.Instance.AdvanceToNextWorld();
        }
        else
        {
            LogError("WorldQuestManager not found! Cannot advance to next world.");
        }
    }

    // -----------------------------
    // Helpers
    // -----------------------------

    /// <summary>
    /// Returns player position (by tag) or Vector3.zero if not found.
    /// </summary>
    private Vector3 GetPlayerPosition()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            return player.transform.position;
        }
        return Vector3.zero;
    }

    // -----------------------------
    // Resume logic
    // -----------------------------

    /// <summary>
    /// Resumes quest after load:
    /// - Determines phase from objectives
    /// - Restores fragment cache
    /// - Spawns correct Mona Lisa for current phase
    /// - Rebinds objective activation and music
    /// </summary>
    private void ResumeQuestFromSave()
    {
        Log("📋 Resuming Mona Lisa quest from saved state...");
        loadingFromSave = true;

        if (monaLisaQuest == null) return;

        var talkObjective = monaLisaQuest.GetObjective("talk_mona_lisa");
        var collectObjective = monaLisaQuest.GetObjective("collect_fragments");
        var returnObjective = monaLisaQuest.GetObjective("return_to_mona_lisa");

        CheckAndSkipExistingNPCs();

        if (returnObjective != null && returnObjective.IsCompleted)
        {
            Log("📋 Quest già completata");
            currentPhase = QuestPhase.Completed;
        }
        else if (collectObjective != null && collectObjective.IsCompleted)
        {
            Log("📋 Resuming from Phase 3");
            currentPhase = QuestPhase.Phase3;

            // If objective says complete, assume all fragments are collected.
            collectedFragments = new HashSet<int>(FRAGMENT_IDS);

            StartCoroutine(PlayPhase3Music());
            UpdateObjectiveActivation();
            SpawnMonaLisa2();
        }
        else if (talkObjective != null && talkObjective.IsCompleted)
        {
            Log("📋 Resuming from Phase 2");
            currentPhase = QuestPhase.Phase2;

            StartCoroutine(PlayPhase2Music());
            UpdateObjectiveActivation();
            StartPhase2(); // Rebind inventory listeners and rebuild fragment state.
        }
        else
        {
            Log("📋 Resuming from Phase 1");
            StartPhase1();
        }

        UpdateHUDForCurrentQuest();
    }

    // -----------------------------
    // QuestManager callbacks
    // -----------------------------

    /// <summary>
    /// Generic objective completion callback (currently debug only).
    /// </summary>
    private void OnFragmentObjectiveCompleted(Quest quest, QuestObjective objective)
    {
        if (quest.questID != "mona_lisa_fragments") return;
        Log($"🎯 Fragment objective completed: {objective.description}");
    }

    // -----------------------------
    // Rebinding / Cleanup
    // -----------------------------

    /// <summary>
    /// Rebinds event listeners after load or reactivation.
    /// NOTE: This method currently only adds listeners; ensure you remove first to avoid duplicates.
    /// </summary>
    private void ReactivateAllEventListeners()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnObjectiveCompleted += OnFragmentObjectiveCompleted;
        }

        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.OnItemAdded += OnItemAddedToInventory;
            PlayerInventory.OnInventoryChanged += OnInventoryChanged;
        }

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded += OnFirstMonaLisaDialogueEnded;
            DialogueManager.Instance.OnDialogueEnded += OnSecondMonaLisaDialogueEnded;
        }

        Log("🔗 Tutti gli eventi riattivati per MonaLisaFragmentsQuest");
    }

    /// <summary>
    /// Cleanup: remove event subscriptions to avoid leaks and duplicate callbacks.
    /// </summary>
    private void OnDestroy()
    {
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.OnObjectiveCompleted -= OnFragmentObjectiveCompleted;
        }

        if (PlayerInventory.Instance != null)
        {
            PlayerInventory.OnItemAdded -= OnItemAddedToInventory;
            PlayerInventory.OnInventoryChanged -= OnInventoryChanged;
        }

        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded -= OnFirstMonaLisaDialogueEnded;
            DialogueManager.Instance.OnDialogueEnded -= OnSecondMonaLisaDialogueEnded;
        }
    }

    // -----------------------------
    // Debug
    // -----------------------------

    [ContextMenu("Force Reactivate Quest")]
    public void ForceReactivateQuest()
    {
        ReactivateAfterLoad(false);
    }
}
