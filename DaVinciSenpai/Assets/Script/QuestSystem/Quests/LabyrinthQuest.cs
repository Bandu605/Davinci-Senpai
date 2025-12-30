// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/LabyrinthQuest.cs
// Version: beta 1.3.0 - Final boss battle started like TutorialQuest + ClosingScene routing
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Quest controller per "Labyrinth Escape".
/// Flow:
/// 1) Spawn Rac_Dialogue -> finito dialogo "rac_encounter" -> alza labirinto -> spawn Rac_Battle
/// 2) Interagisci con Rac_Battle -> parte dialogo "final_canvas"
/// 3) Alla fine del dialogo "final_canvas":
///    - configuriamo router post-vittoria: LoadSpecificScene(ClosingScene) + quest update/complete
///    - avviamo la battle additiva (come TutorialQuest) usando TemporarySceneManager.StartBattle(finalBossEnemies)
/// 4) A WIN: BattleEndState legge router e carica ClosingScene (con eventuale quest update)
/// </summary>
public class LabyrinthQuest : MonoBehaviour
{
    // -----------------------------
    // AUDIO
    // -----------------------------
    [Header("AUDIO")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip labyrinthNoise;
    [SerializeField] private AudioClip labyrinthRiseSound;

    [Header("Audio Settings")]
    [SerializeField] private AudioClip questStartSound;
    [SerializeField] private AudioClip questCompleteSound;
    [SerializeField] private AudioClip phaseCompleteSound;
    [SerializeField] private float questVolume = 1.0f;

    private const string PHASE_COMPLETE_SOUND = "phase_complete";
    private const string QUEST_START_SOUND = "quest_start";
    private const string QUEST_COMPLETE_SOUND = "quest_complete";

    // -----------------------------
    // RAC PHASE 1 (DIALOGUE)
    // -----------------------------
    [Header("RAC - PRIMO (Dialogo)")]
    [SerializeField] private Transform racSpawn1;
    [SerializeField] private GameObject racPrefab1;

    // -----------------------------
    // RAC PHASE 2 (BATTLE NPC IN ROAMING)
    // -----------------------------
    [Header("RAC - SECONDO (Battaglia in roaming)")]
    [SerializeField] private Transform racSpawn2;
    [SerializeField] private GameObject racPrefab2;

    // -----------------------------
    // FINAL BOSS -> BATTLE (ADD)
    // -----------------------------
    [Header("FINAL BOSS -> Battle (Additive)")]
    [SerializeField] private List<EnemyCharacter> finalBossEnemies = new List<EnemyCharacter>();
    [SerializeField] private float startFinalBattleDelaySeconds = 0.8f;

    [Header("POST WIN ROUTING")]
    [SerializeField] private string closingSceneName = "ClosingScene";

    // -----------------------------
    // LABYRINTH OBJECTS
    // -----------------------------
    [Header("LABYRINTH OBJECTS")]
    [SerializeField] private GameObject labyrinth;
    [SerializeField] private GameObject invisibleWall;

    [Header("TIMING")]
    [SerializeField] private float labyrinthRiseDuration = 12f;

    // -----------------------------
    // DIALOGUE IDS
    // -----------------------------
    [Header("DIALOGUE EVENT LISTENER")]
    [SerializeField] private string racEncounterDialogueID = "rac_encounter";
    [SerializeField] private string finalCanvasDialogueID = "final_canvas";

    // -----------------------------
    // AUTO START
    // -----------------------------
    [Header("Auto Start")]
    [SerializeField] private bool autoStartQuest = true;

    // -----------------------------
    // RUNTIME STATE
    // -----------------------------
    private Quest labyrinthQuest;
    private bool talkedToRac = false;
    private bool racDefeated = false;

    private GameObject spawnedRac1;
    private GameObject spawnedRac2;

    private Vector3 labyrinthOriginalPosition;

    private bool questStarted = false;
    private bool loadingFromSave = false;

    // -----------------------------
    // UNITY
    // -----------------------------
    private void Start()
    {
        Debug.Log("🎬 LabyrinthQuest Start");

        if (labyrinth != null)
        {
            labyrinthOriginalPosition = labyrinth.transform.position;
            labyrinth.transform.position = new Vector3(
                labyrinthOriginalPosition.x,
                labyrinthOriginalPosition.y - 9f,
                labyrinthOriginalPosition.z
            );
        }

        if (invisibleWall != null)
            invisibleWall.SetActive(true);

        StartCoroutine(InitializeQuest());
    }

    private IEnumerator InitializeQuest()
    {
        Debug.Log("🔄 Inizializzazione LabyrinthQuest...");

        while (QuestManager.Instance == null)
            yield return new WaitForSeconds(0.1f);

        yield return StartCoroutine(InitializeAudio());

        RegisterQuest();
        SubscribeToDialogueEvents();

        yield return new WaitForSeconds(0.3f);

        if (!questStarted && autoStartQuest)
        {
            if (!QuestManager.Instance.IsQuestActive("labyrinth_escape"))
            {
                Debug.Log("🚀 Avvio Labyrinth Quest");
                StartLabyrinthQuest();
            }
            else
            {
                Debug.Log("ℹ️ Labyrinth quest already active from save");
                questStarted = true;
                ResumeQuestFromSave();
            }
        }
    }

    // -----------------------------
    // AUDIO
    // -----------------------------
    private IEnumerator InitializeAudio()
    {
        Debug.Log("🎵 Initializing AudioManager connection for Labyrinth...");

        float timeout = 5f;
        float timer = 0f;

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

        // Difensivo: rimuove AudioSource locale
        AudioSource localSource = GetComponent<AudioSource>();
        if (localSource != null)
        {
            Debug.LogError("❌ TROVATO AudioSource LOCALE su LabyrinthQuest - RIMUOVO!");
            DestroyImmediate(localSource);
        }

        if (backgroundMusic != null)
            AudioManager.instance.PlayMusicWithCrossfade(backgroundMusic);

        if (labyrinthNoise != null)
            AudioManager.instance.PlaySFX(labyrinthNoise, 0.5f);
    }

    private void PlayQuestSound(AudioClip clip, string fallbackKey)
    {
        if (AudioManager.instance == null) return;

        if (clip != null)
            AudioManager.instance.PlaySFX(clip, questVolume);
        else if (!string.IsNullOrEmpty(fallbackKey) && AudioManager.instance.HasSFX(fallbackKey))
            AudioManager.instance.PlaySFX(fallbackKey);
    }

    private void PlayPhaseCompleteSound()
    {
        if (AudioManager.instance == null) return;

        if (phaseCompleteSound != null)
            AudioManager.instance.PlaySFX(phaseCompleteSound, questVolume);
        else if (AudioManager.instance.HasSFX(PHASE_COMPLETE_SOUND))
            AudioManager.instance.PlaySFX(PHASE_COMPLETE_SOUND);
    }

    private void PlayQuestCompleteSound()
    {
        if (AudioManager.instance == null) return;

        if (questCompleteSound != null)
            AudioManager.instance.PlaySFX(questCompleteSound, questVolume * 1.2f);
        else if (AudioManager.instance.HasSFX(QUEST_COMPLETE_SOUND))
            AudioManager.instance.PlaySFX(QUEST_COMPLETE_SOUND);
    }

    // -----------------------------
    // QUEST REGISTER / START
    // -----------------------------
    private void RegisterQuest()
    {
        if (QuestManager.Instance != null && QuestManager.Instance.IsQuestActive("labyrinth_escape"))
        {
            Debug.Log("ℹ️ Labyrinth quest already active - skipping registration");
            labyrinthQuest = QuestManager.Instance.GetActiveQuest("labyrinth_escape");
            return;
        }

        labyrinthQuest = new Quest
        {
            questID = "labyrinth_escape",
            questName = "Il Labirinto Vivente",
            questDescription = "Sopravvivi al labirinto di Rac e sconfiggilo per salvare Leonardo.",
            questType = QuestType.Main,
            objectives = new List<QuestObjective>
            {
                new QuestObjective
                {
                    objectiveID = "talk_to_rac",
                    description = "Talk to Rac",
                    type = ObjectiveType.Simple,
                    targetProgress = 1,
                    currentProgress = 0,
                    isActive = true,
                    wasNotified = false
                },
                new QuestObjective
                {
                    objectiveID = "defeat_rac",
                    description = "Find and defeat Rac",
                    type = ObjectiveType.Simple,
                    targetProgress = 1,
                    currentProgress = 0,
                    isActive = false,
                    wasNotified = false
                }
            }
        };

        QuestManager.Instance.RegisterQuest(labyrinthQuest);
        Debug.Log("✅ LabyrinthQuest registered successfully");
    }

    private void StartQuestManually()
    {
        if (QuestManager.Instance == null) return;

        labyrinthQuest.status = QuestStatus.Active;
        labyrinthQuest.startTime = Time.time;

        var activeQuestsField = typeof(QuestManager).GetField("activeQuests",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (activeQuestsField != null)
        {
            var activeQuests = (List<Quest>)activeQuestsField.GetValue(QuestManager.Instance);
            activeQuests.Add(labyrinthQuest);
        }

        QuestManager.Instance.OnQuestStarted?.Invoke(labyrinthQuest);
        questStarted = true;

        Debug.Log("✅ Quest labirinto avviata MANUALMENTE");
        UpdateHUD();
    }

    public void StartLabyrinthQuest()
    {
        Debug.Log("🏰 StartLabyrinthQuest chiamato - Forzando avvio");
        StartQuestManually();

        SpawnRac1();
        UpdateHUD();

        PlayQuestSound(questStartSound, QUEST_START_SOUND);
        Debug.Log("✅ Labyrinth Quest avviata");
    }

    // -----------------------------
    // DIALOGUE EVENTS
    // -----------------------------
    private void SubscribeToDialogueEvents()
    {
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded += OnDialogueEnded;
            Debug.Log("✅ Sottoscritto agli eventi DialogueManager");
        }
        else
        {
            Debug.LogWarning("⚠️ DialogueManager non trovato per sottoscrizione eventi");
        }
    }

    private void OnDialogueEnded(DialogueTree tree)
    {
        if (tree == null) return;

        Debug.Log($"💬 Dialogo completato: {tree.treeID}");

        if (tree.treeID == racEncounterDialogueID && !talkedToRac)
        {
            CompleteRacDialogue();
        }
        else if (tree.treeID == finalCanvasDialogueID && !racDefeated)
        {
            // ✅ QUI È IL PUNTO CHIAVE: COME NEL TUTORIAL
            Debug.Log("⚙️ Final dialogue ended -> preparo routing post-vittoria (closing + quest update)");
            PrepareFinalBossBattlePostWinRouting();

            // Avvio battle additiva (non dipende da CustomEvent del dialogue)
            StartCoroutine(StartFinalBossBattleAfterDelay(startFinalBattleDelaySeconds));
        }
    }

    // -----------------------------
    // PHASE 1 COMPLETE
    // -----------------------------
    private void CompleteRacDialogue()
    {
        talkedToRac = true;
        Debug.Log("👋 Primo dialogo con Rac completato");

        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.UpdateObjective("labyrinth_escape", "talk_to_rac");

            var defeatObjective = labyrinthQuest.GetObjective("defeat_rac");
            if (defeatObjective != null)
                defeatObjective.isActive = true;
        }

        PlayPhaseCompleteSound();
        StartCoroutine(RaiseLabyrinth());

        UpdateHUD();
    }

    private IEnumerator RaiseLabyrinth()
    {
        if (labyrinth == null) yield break;

        Debug.Log($"⬆️ Alzando il labirinto... Durata: {labyrinthRiseDuration}s");

        if (AudioManager.instance != null && labyrinthRiseSound != null)
            AudioManager.instance.PlaySFX(labyrinthRiseSound, 0.8f);

        Vector3 startPosition = labyrinth.transform.position;
        Vector3 targetPosition = labyrinthOriginalPosition;

        float elapsed = 0f;
        while (elapsed < labyrinthRiseDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / labyrinthRiseDuration);
            labyrinth.transform.position = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        labyrinth.transform.position = targetPosition;

        if (invisibleWall != null)
            invisibleWall.SetActive(false);

        if (spawnedRac1 != null)
        {
            Destroy(spawnedRac1);
            spawnedRac1 = null;
        }

        SpawnRac2();
        UpdateHUD();
    }

    // -----------------------------
    // SPAWN RAC
    // -----------------------------
    private void SpawnRac1()
    {
        if (loadingFromSave && spawnedRac1 != null && spawnedRac1.activeSelf) return;

        if (racSpawn1 == null || racPrefab1 == null)
        {
            Debug.LogError("❌ RacSpawn1 o RacPrefab1 non assegnati!");
            return;
        }

        if (spawnedRac1 != null) Destroy(spawnedRac1);

        spawnedRac1 = Instantiate(racPrefab1, racSpawn1.position, racSpawn1.rotation);
        spawnedRac1.name = "Rac_Dialogue";
        MarkAsQuestSpawnedNoWorldSave(spawnedRac1);

        Debug.Log($"🗣️ Rac dialogo spawnato a {racSpawn1.position}");
    }

    private void SpawnRac2()
    {
        if (loadingFromSave && spawnedRac2 != null && spawnedRac2.activeSelf) return;

        if (racSpawn2 == null || racPrefab2 == null)
        {
            Debug.LogError("❌ RacSpawn2 o RacPrefab2 non assegnati!");
            return;
        }

        if (spawnedRac2 != null) Destroy(spawnedRac2);

        spawnedRac2 = Instantiate(racPrefab2, racSpawn2.position, racSpawn2.rotation);
        spawnedRac2.name = "Rac_Battle";
        MarkAsQuestSpawnedNoWorldSave(spawnedRac2);

        Debug.Log($"👹 Rac battaglia spawnato a {racSpawn2.position}");
    }

    // -----------------------------
    // FINAL BOSS ROUTING + START BATTLE
    // -----------------------------
    private void PrepareFinalBossBattlePostWinRouting()
    {
        // ✅ A WIN: vogliamo ClosingScene + quest update/complete
        BattlePostActionRouter.ConfigureForLoadSpecificScene(
            closingSceneName,
            "labyrinth_escape:defeat_rac:1",
            "labyrinth_escape"
        );

        Debug.Log($"✅ Router set: LoadSpecificScene -> {closingSceneName} + questUpdate 'labyrinth_escape:defeat_rac:1'");
    }

    private IEnumerator StartFinalBossBattleAfterDelay(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        if (finalBossEnemies == null || finalBossEnemies.Count == 0)
        {
            Debug.LogError("[LabyrinthQuest] finalBossEnemies vuoto! Non posso avviare la battle finale.");
            yield break;
        }

        // Lock battle (se lo usi nel roaming)
        if (EnemyBattleCoordinator.Instance != null)
        {
            EnemyBattleCoordinator.Instance.TriggerBattle();
            EnemyBattleCoordinator.Instance.MarkBattleEntered();
        }

        if (TemporarySceneManager.Instance != null)
        {
            BattleMusicController.Instance?.StartBattleMusic();
            TemporarySceneManager.Instance.StartBattle(finalBossEnemies);
            Debug.Log("✅ [LabyrinthQuest] StartBattle(finalBossEnemies) chiamato.");
        }
        else
        {
            Debug.LogError("[LabyrinthQuest] TemporarySceneManager.Instance NULL! Impossibile avviare battle.");
        }
    }

    // -----------------------------
    // RESUME / RESTORE
    // -----------------------------
    private void ResumeQuestFromSave()
    {
        Debug.Log("📋 Resuming Labyrinth quest from saved state...");
        loadingFromSave = true;

        labyrinthQuest = QuestManager.Instance.GetActiveQuest("labyrinth_escape");
        if (labyrinthQuest == null)
        {
            Debug.LogError("❌ Cannot resume: labyrinth quest not found!");
            return;
        }

        CheckAndSkipExistingNPCs();
        RestoreObjectiveStates();
        RestoreLabyrinthState();

        if (backgroundMusic != null && AudioManager.instance != null)
            AudioManager.instance.PlayMusicWithCrossfade(backgroundMusic);

        Debug.Log("✅ Labyrinth quest ripresa dal salvataggio");
    }

    public void ReactivateAfterLoad(bool fromSave = false)
    {
        Debug.Log($"🔄 LabyrinthQuest: ReactivateAfterLoad (fromSave={fromSave})");
        loadingFromSave = fromSave;

        labyrinthQuest = QuestManager.Instance.GetActiveQuest("labyrinth_escape");
        if (labyrinthQuest == null) return;

        RestoreObjectiveStates();
        if (loadingFromSave) CheckAndSkipExistingNPCs();
        RestoreLabyrinthState();
    }

    private void CheckAndSkipExistingNPCs()
    {
        GameObject existingRac1 = GameObject.Find("Rac_Dialogue");
        if (existingRac1 != null) spawnedRac1 = existingRac1;

        GameObject existingRac2 = GameObject.Find("Rac_Battle");
        if (existingRac2 != null) spawnedRac2 = existingRac2;
    }

    private void RestoreObjectiveStates()
    {
        if (labyrinthQuest == null) return;

        var talkObjective = labyrinthQuest.GetObjective("talk_to_rac");
        var defeatObjective = labyrinthQuest.GetObjective("defeat_rac");

        if (talkObjective != null) talkedToRac = talkObjective.IsCompleted;
        if (defeatObjective != null) racDefeated = defeatObjective.IsCompleted;

        Debug.Log($"📊 Restore: TalkedToRac={talkedToRac}, RacDefeated={racDefeated}");
    }

    private void RestoreLabyrinthState()
    {
        if (talkedToRac && labyrinth != null)
        {
            labyrinth.transform.position = labyrinthOriginalPosition;

            if (invisibleWall != null)
                invisibleWall.SetActive(false);

            if (spawnedRac1 != null)
            {
                Destroy(spawnedRac1);
                spawnedRac1 = null;
            }

            if (!racDefeated && spawnedRac2 == null)
                SpawnRac2();
        }
        else if (!talkedToRac)
        {
            if (labyrinth != null)
            {
                labyrinth.transform.position = new Vector3(
                    labyrinthOriginalPosition.x,
                    labyrinthOriginalPosition.y - 9f,
                    labyrinthOriginalPosition.z
                );
            }

            if (invisibleWall != null)
                invisibleWall.SetActive(true);

            if (spawnedRac1 == null)
                SpawnRac1();
        }

        UpdateHUD();
    }

    // -----------------------------
    // HUD + SAVE HELPERS
    // -----------------------------
    private void UpdateHUD()
    {
        var questHUD = FindObjectOfType<SimpleQuestHUD>();
        if (questHUD != null)
        {
            var method = questHUD.GetType().GetMethod("ForceUpdate");
            method?.Invoke(questHUD, null);
        }
    }

    private void MarkAsQuestSpawnedNoWorldSave(GameObject go)
    {
        if (go == null) return;
        var saveable = go.GetComponent<SaveableEntity>();
        if (saveable != null) saveable.SetSaveInWorldState(false);
    }

    // -----------------------------
    // DEBUG (DEVE RIMANERE COSÌ - richiesta Lorenzo)
    // -----------------------------
    [ContextMenu("DEBUG Reset Labyrinth Down")]
    public void DebugResetLabyrinthDown()
    {
        Debug.Log("🧩 DebugResetLabyrinthDown()");

        if (labyrinth != null)
        {
            labyrinth.transform.position = new Vector3(
                labyrinthOriginalPosition.x,
                labyrinthOriginalPosition.y - 9f,
                labyrinthOriginalPosition.z
            );
        }

        UpdateHUD();
    }

    // -----------------------------
    // CLEANUP
    // -----------------------------
    private void OnDestroy()
    {
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.OnDialogueEnded -= OnDialogueEnded;
            Debug.Log("✅ Scollegato dagli eventi DialogueManager");
        }
    }
}
