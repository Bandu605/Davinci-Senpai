// -----------------------------------------------------------------------------------------
// File: Script/menu/InicialMenu.cs
// Version: betha 1.1.0
// Modified By: Lara, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;          // For TMP_Text
using UnityEngine.UI; // For Slider

/// <summary>
/// Controller principale per il menu iniziale del gioco.
/// Gestisce navigazione, impostazioni audio, salvataggi e transizioni tra scene.
/// </summary>
/// <remarks>
/// Responsabilità:
/// - Gestione UI menu principale
/// - Controllo volume e impostazioni audio
/// - Avvio nuova partita / caricamento salvataggi
/// - Transizioni audio fluide tra menu e gameplay
/// - Integrazione con AudioManager e sistemi di salvataggio
/// </remarks>
public class InicialMenuController : MonoBehaviour
{
    // ===================================
    // SERIALIZED FIELDS - AUDIO SETTINGS
    // ===================================

    [Header("Volume setting")]
    [SerializeField] private TMP_Text volumenTxtValue = null;     // Text UI per valore volume
    [SerializeField] private Slider volumenslider = null;        // Slider UI per controllo volume
    [SerializeField] private float defaultVolume = 0.5f;         // Valore volume predefinito
    [SerializeField] private GameObject comfirmationPrompt = null; // Prompt conferma impostazioni

    // ===================================
    // SERIALIZED FIELDS - SCENE MANAGEMENT
    // ===================================

    [Header("Levels To load")]
    public string _newGameLevel;                                 // Nome scena nuova partita
    [SerializeField] private GameObject NoSavedGamePanel = null; // Panel "nessun salvataggio"

    // ===================================
    // SERIALIZED FIELDS - AUDIO TRANSITION
    // ===================================

    [Header("Audio Transition")]
    [SerializeField] private AudioClip menuMusic;                // Musica specifica menu
    [SerializeField] private bool stopMenuMusicOnStartGame = true; // Flag stop musica al cambio scena

    // ===================================
    // PRIVATE FIELDS
    // ===================================

    private AudioManager audioManager;                           // Riferimento al manager audio
    private bool isChangingScene = false;                        // Flag prevenzione click multipli

    // ===================================
    // UNITY LIFECYCLE - START
    // ===================================

    /// <summary>
    /// Inizializzazione del controller del menu
    /// </summary>
    private void Start()
    {
        Debug.Log("🎮 Menu Start chiamato");

        // Cerca l'AudioManager se esiste già
        FindAudioManager();

        // Se esiste l'AudioManager, lascia che gestisca tutto il volume
        if (audioManager != null)
        {
            Debug.Log("✅ AudioManager trovato nel menu");

            // Usa i valori salvati dall'AudioManager
            float savedVolume = PlayerPrefs.GetFloat("MasterVolume", defaultVolume);

            // Configura l'UI con il valore salvato
            volumenslider.value = savedVolume;
            volumenTxtValue.text = (savedVolume * 100).ToString("0") + "%";

            // Riproduci la musica del menu se specificata
            if (menuMusic != null)
            {
                PlayMenuMusic();
            }
            else
            {
                Debug.Log("ℹ️ Nessuna musica specifica per il menu - usando default");
            }

            Debug.Log("🎵 Menu sincronizzato con AudioManager");
        }
        else
        {
            Debug.LogWarning("⚠️ AudioManager non trovato - usando fallback");

            // Fallback: usa AudioListener solo se AudioManager non esiste
            float savedVolume = PlayerPrefs.GetFloat("masterVolume", defaultVolume);
            AudioListener.volume = savedVolume;
            volumenslider.value = savedVolume;
            volumenTxtValue.text = (savedVolume * 100).ToString("0") + "%";
        }

        // Assicuriamoci che il gioco non sia in pausa nel menu iniziale
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Nascondi il pannello "no saved game" all'inizio
        if (NoSavedGamePanel != null)
            NoSavedGamePanel.SetActive(false);
    }

    // ===================================
    // PRIVATE METHODS - AUDIO MANAGEMENT
    // ===================================

    /// <summary>
    /// Cerca l'AudioManager nella scena
    /// </summary>
    private void FindAudioManager()
    {
        audioManager = FindObjectOfType<AudioManager>();
        if (audioManager == null)
        {
            Debug.LogWarning("🔍 AudioManager non trovato al primo tentativo - riprovo...");
            StartCoroutine(FindAudioManagerDelayed());
        }
    }

    /// <summary>
    /// Cerca l'AudioManager con ritardo (per casi di inizializzazione asincrona)
    /// </summary>
    private IEnumerator FindAudioManagerDelayed()
    {
        yield return new WaitForSeconds(0.1f);
        audioManager = FindObjectOfType<AudioManager>();
        if (audioManager != null)
        {
            Debug.Log("✅ AudioManager trovato dopo attesa");
        }
        else
        {
            Debug.LogError("❌ AudioManager non trovato nemmeno dopo attesa");
        }
    }

    /// <summary>
    /// Riproduce la musica specifica del menu
    /// </summary>
    private void PlayMenuMusic()
    {
        if (audioManager != null && menuMusic != null)
        {
            AudioClip currentMusic = audioManager.GetCurrentMusic();
            if (currentMusic != menuMusic || !audioManager.IsPlayingMusic())
            {
                audioManager.PlayMusicImmediate(menuMusic);
                Debug.Log($"🎵 Riproducendo musica del menu: {menuMusic.name}");
            }
            else
            {
                Debug.Log($"🎵 Musica del menu già in riproduzione: {menuMusic.name}");
            }
        }
        else if (menuMusic == null)
        {
            Debug.LogWarning("⚠️ Nessuna musica del menu assegnata nell'Inspector!");
        }
    }

    /// <summary>
    /// Ferma la musica del menu
    /// </summary>
    private void StopMenuMusic()
    {
        Debug.Log("🔇 Fermata della musica del menu...");

        if (audioManager != null)
        {
            audioManager.StopMusicImmediate();
            Debug.Log("⏹️ Musica fermata immediatamente via AudioManager");
        }
        else
        {
            Debug.LogWarning("⚠️ AudioManager non trovato - impossibile fermare la musica");
        }
    }

    // ===================================
    // PUBLIC METHODS - GAME NAVIGATION
    // ===================================

    /// <summary>
    /// Gestisce il clic su "Nuova Partita"
    /// </summary>
    public void NewGamePanelYes()
    {
        if (isChangingScene) return; // Previene doppi clic

        Debug.Log("🚀 Avvio nuovo gioco...");
        isChangingScene = true;

        // PREPARA NUOVA PARTITA: Pulisci lo stato delle missioni
        PrepareForNewGame();

        // FERMA la musica del menu PRIMA del cambio scena
        StopMenuMusic();

        // Aspetta che l'audio si fermi completamente
        StartCoroutine(LoadSceneAfterAudioStop(_newGameLevel));
    }

    /// <summary>
    /// Gestisce il clic su "Carica Partita"
    /// </summary>
    public void LoadGamePanelYes()
    {
        if (isChangingScene) return; // Previene doppi clic

        Debug.Log("📂 Richiesto caricamento partita salvata...");

        // Controlla se esiste un salvataggio
        if (!CheckForExistingSave())
        {
            Debug.LogWarning("⚠️ Nessun salvataggio trovato.");
            if (NoSavedGamePanel != null)
            {
                NoSavedGamePanel.SetActive(true);
                StartCoroutine(HideNoSavePanelAfterDelay());
            }
            return;
        }

        isChangingScene = true;

        // FERMA la musica del menu PRIMA del cambio scena
        StopMenuMusic();

        // Aspetta che l'audio si fermi completamente e poi carica tramite GameSaveManager
        StartCoroutine(LoadSavedGameAfterAudioStop());
    }

    /// <summary>
    /// Gestisce il clic su "Esci"
    /// </summary>
    public void ExitButton()
    {
        Debug.Log("🚪 Uscita dal gioco...");
        SaveVolumeToAudioManager();

        // Assicurati che i file temporanei vengano puliti prima di uscire
        CleanupBeforeExit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ===================================
    // PRIVATE METHODS - SCENE TRANSITION
    // ===================================

    /// <summary>
    /// Nasconde il panel "nessun salvataggio" dopo un ritardo
    /// </summary>
    private IEnumerator HideNoSavePanelAfterDelay()
    {
        yield return new WaitForSeconds(3f);
        if (NoSavedGamePanel != null)
            NoSavedGamePanel.SetActive(false);
        isChangingScene = false;
    }

    /// <summary>
    /// Carica una scena dopo aver fermato l'audio del menu
    /// </summary>
    /// <param name="sceneName">Nome della scena da caricare</param>
    private IEnumerator LoadSceneAfterAudioStop(string sceneName)
    {
        Debug.Log($"⏳ Attendo che l'audio si fermi prima di caricare: {sceneName}");

        // Attendi 2 frame per sicurezza
        for (int i = 0; i < 2; i++)
        {
            yield return null;
        }

        SaveVolumeToAudioManager();

        Debug.Log($"📦 Richiesta di caricamento scena: {sceneName}");

        // Usa il LoadingScreenUI se esiste
        if (LoadingScreenUI.Instance != null)
        {
            Debug.Log("🟦 Uso LoadingScreenUI per il cambio scena (New Game)");
            LoadingScreenUI.Instance.LoadSceneWithLoading(sceneName);
        }
        else
        {
            Debug.LogWarning("🟨 LoadingScreenUI non trovato, uso SceneManager.LoadScene");
            SceneManager.LoadScene(sceneName);
        }

        // non resetto isChangingScene: blocco doppi click
    }

    /// <summary>
    /// Carica un salvataggio dopo aver fermato l'audio del menu
    /// </summary>
    /// <remarks>
    /// Variante per il caricamento da salvataggio.
    /// Qui NON usiamo LoadingScreenUI per evitare di chiamare LoadScene due volte:
    /// la scena viene caricata direttamente dal GameSaveManager.
    /// </remarks>
    private IEnumerator LoadSavedGameAfterAudioStop()
    {
        Debug.Log("⏳ Attendo che l'audio si fermi prima di caricare il salvataggio...");

        for (int i = 0; i < 2; i++)
        {
            yield return null;
        }

        SaveVolumeToAudioManager();

        if (GameSaveManager.Instance != null)
        {
            Debug.Log("📂 Avvio caricamento tramite GameSaveManager (slot 'save1')");
            GameSaveManager.Instance.LoadGame("save1");
        }
        else
        {
            Debug.LogError("❌ GameSaveManager.Instance è null durante LoadSavedGameAfterAudioStop");
            if (NoSavedGamePanel != null)
            {
                NoSavedGamePanel.SetActive(true);
                StartCoroutine(HideNoSavePanelAfterDelay());
            }
        }
    }

    // ===================================
    // PUBLIC METHODS - AUDIO CONTROL
    // ===================================

    /// <summary>
    /// Imposta il volume master
    /// </summary>
    /// <param name="volume">Valore volume normalizzato (0-1)</param>
    public void SetVolume(float volume)
    {
        // Aggiorna l'UI
        volumenTxtValue.text = (volume * 100).ToString("0") + "%";

        if (audioManager != null)
        {
            audioManager.SetMasterVolume(volume);
            Debug.Log($"🎵 Volume impostato via AudioManager: {volume}");
        }
        else
        {
            AudioListener.volume = volume;
        }
    }

    /// <summary>
    /// Applica e salva le impostazioni del volume
    /// </summary>
    public void VolumeApply()
    {
        if (audioManager != null)
        {
            audioManager.SaveVolumeSettings();
            Debug.Log("💾 Impostazioni salvate via AudioManager");
        }
        else
        {
            PlayerPrefs.SetFloat("masterVolume", AudioListener.volume);
            PlayerPrefs.Save();
            Debug.Log("💾 Impostazioni salvate manualmente");
        }

        StartCoroutine(ConfirmationBox());
    }

    /// <summary>
    /// Resetta le impostazioni audio ai valori predefiniti
    /// </summary>
    /// <param name="MenuType">Tipo di menu ("Audio" per reset audio)</param>
    public void Resetbutton(string MenuType)
    {
        if (MenuType == "Audio")
        {
            if (audioManager != null)
            {
                audioManager.ResetVolumesToDefault();
                volumenslider.value = 1.0f;
                volumenTxtValue.text = "100%";
                VolumeApply();
                Debug.Log("🔊 Volume resettato ai valori di default");
            }
            else
            {
                float volume = defaultVolume;
                SetVolume(volume);
                volumenslider.value = volume;
                volumenTxtValue.text = (volume * 100).ToString("0") + "%";
                VolumeApply();
            }
        }
    }

    /// <summary>
    /// Mostra un box di conferma temporaneo
    /// </summary>
    public IEnumerator ConfirmationBox()
    {
        if (comfirmationPrompt != null)
        {
            comfirmationPrompt.SetActive(true);
            yield return new WaitForSeconds(2);
            comfirmationPrompt.SetActive(false);
        }
    }

    /// <summary>
    /// Salva le impostazioni del volume nell'AudioManager
    /// </summary>
    private void SaveVolumeToAudioManager()
    {
        if (audioManager != null)
        {
            audioManager.SaveVolumeSettings();
            Debug.Log("💾 Impostazioni audio salvate via AudioManager");
        }
        else
        {
            PlayerPrefs.Save();
            Debug.Log("💾 Impostazioni audio salvate manualmente");
        }
    }

    // ===================================
    // PRIVATE METHODS - SAVE MANAGEMENT
    // ===================================

    /// <summary>
    /// Verifica l'esistenza di un salvataggio
    /// </summary>
    /// <returns>True se esiste un salvataggio, False altrimenti</returns>
    private bool CheckForExistingSave()
    {
        // Controlla tramite GameSaveManager
        if (GameSaveManager.Instance != null)
        {
            return GameSaveManager.Instance.HasSave("save1");
        }

        // Fallback: controlla direttamente il file
        string savePath = System.IO.Path.Combine(Application.persistentDataPath, "save1.json");
        return System.IO.File.Exists(savePath);
    }

    /// <summary>
    /// Prepara il gioco per una nuova partita
    /// </summary>
    /// <remarks>
    /// Pulisce file temporanei, resetta stati missioni e inizializza nuova sessione
    /// </remarks>
    private void PrepareForNewGame()
    {
        Debug.Log("🧹 Preparazione nuova partita...");

        // 1. Pulisci i file temporanei delle missioni
        CleanTemporaryQuestFiles();

        // 2. Resetta lo stato delle missioni in memoria
        ResetQuestState();

        // 3. Avvia una nuova sessione (usa metodo pubblico se disponibile)
        StartNewGameSession();
    }

    /// <summary>
    /// Pulisce i file temporanei delle missioni
    /// </summary>
    private void CleanTemporaryQuestFiles()
    {
        Debug.Log("🗑️ Pulizia file temporanei missioni...");

        // File temporaneo delle missioni
        string tempQuestFile = System.IO.Path.Combine(Application.persistentDataPath, "quest_temp.json");
        if (System.IO.File.Exists(tempQuestFile))
        {
            System.IO.File.Delete(tempQuestFile);
            Debug.Log("✅ quest_temp.json eliminato");
        }

        // Se esiste QuestSaveSystem, assicurati che sia in modalità temporanea
        if (QuestSaveSystem.Instance != null)
        {
            var field = QuestSaveSystem.Instance.GetType().GetField("isTemporaryFile",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(QuestSaveSystem.Instance, true);
                Debug.Log("🔄 QuestSaveSystem impostato in modalità temporanea");
            }

            // Chiama il metodo pubblico DeleteTemporarySave se esiste
            var deleteMethod = QuestSaveSystem.Instance.GetType().GetMethod("DeleteTemporarySave");
            if (deleteMethod != null)
            {
                deleteMethod.Invoke(QuestSaveSystem.Instance, null);
                Debug.Log("✅ DeleteTemporarySave chiamato");
            }
        }
    }

    /// <summary>
    /// Resetta lo stato delle missioni in memoria
    /// </summary>
    private void ResetQuestState()
    {
        Debug.Log("🔄 Reset stato missioni in memoria...");

        if (QuestManager.Instance != null)
        {
            // Usa reflection per resettare le liste interne
            var activeQuestsField = typeof(QuestManager).GetField("activeQuests",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var completedQuestsField = typeof(QuestManager).GetField("completedQuests",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var questDatabaseField = typeof(QuestManager).GetField("questDatabase",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (activeQuestsField != null)
            {
                activeQuestsField.SetValue(QuestManager.Instance, new System.Collections.Generic.List<Quest>());
                Debug.Log("🧹 Lista missioni attive resettata");
            }

            if (completedQuestsField != null)
            {
                completedQuestsField.SetValue(QuestManager.Instance, new System.Collections.Generic.List<Quest>());
                Debug.Log("🧹 Lista missioni completate resettata");
            }

            // Resetta gli stati delle missioni nel database
            if (questDatabaseField != null)
            {
                var questDatabase = (System.Collections.Generic.Dictionary<string, Quest>)questDatabaseField.GetValue(QuestManager.Instance);
                if (questDatabase != null)
                {
                    foreach (var quest in questDatabase.Values)
                    {
                        quest.status = QuestStatus.NotStarted;
                        foreach (var objective in quest.objectives)
                        {
                            objective.currentProgress = 0;
                            objective.isActive = false;
                            objective.wasNotified = false;
                        }
                    }
                    Debug.Log($"🧹 Stati di {questDatabase.Count} missioni nel database resettati");
                }
            }
        }
        else
        {
            Debug.LogWarning("⚠️ QuestManager non trovato - impossibile resettare stato missioni");
        }
    }

    /// <summary>
    /// Avvia una nuova sessione di gioco
    /// </summary>
    private void StartNewGameSession()
    {
        // Usa il metodo pubblico StartNewGame di GameSessionManager se esiste
        if (GameSessionManager.Instance != null)
        {
            // Verifica se esiste un metodo pubblico StartNewGame
            var startNewGameMethod = typeof(GameSessionManager).GetMethod("StartNewGame");
            if (startNewGameMethod != null)
            {
                startNewGameMethod.Invoke(GameSessionManager.Instance, null);
                Debug.Log("🎮 Nuova sessione avviata tramite GameSessionManager");
            }
            else
            {
                Debug.LogWarning("⚠️ Metodo StartNewGame non trovato in GameSessionManager");
            }
        }
    }

    /// <summary>
    /// Pulisce file temporanei prima di uscire dal gioco
    /// </summary>
    private void CleanupBeforeExit()
    {
        Debug.Log("🧹 Pulizia prima di uscire dal gioco...");

        // Pulisci file temporanei
        CleanTemporaryQuestFiles();

        // Usa il metodo pubblico ForceCleanTemporaryFiles se esiste
        if (GameSessionManager.Instance != null)
        {
            var cleanMethod = typeof(GameSessionManager).GetMethod("ForceCleanTemporaryFiles");
            if (cleanMethod != null)
            {
                cleanMethod.Invoke(GameSessionManager.Instance, null);
                Debug.Log("✅ ForceCleanTemporaryFiles chiamato");
            }
        }
    }

    // ===================================
    // DEBUG METHODS (CONTEXT MENU)
    // ===================================

    [ContextMenu("Test: Ferma musica menu")]
    public void TestStopMenuMusic()
    {
        StopMenuMusic();
    }

    [ContextMenu("Test: Riproduci musica menu")]
    public void TestPlayMenuMusic()
    {
        PlayMenuMusic();
    }

    [ContextMenu("Sincronizza con AudioManager")]
    public void SyncWithAudioManager()
    {
        audioManager = FindObjectOfType<AudioManager>();
        if (audioManager != null)
        {
            float masterVol = audioManager.masterVolume;
            volumenslider.value = masterVol;
            volumenTxtValue.text = (masterVol * 100).ToString("0") + "%";
            Debug.Log($"🔁 Menu sincronizzato con AudioManager: {masterVol}");
        }
        else
        {
            Debug.LogError("❌ AudioManager non trovato!");
        }
    }

    [ContextMenu("Debug Stato Audio")]
    public void DebugAudioStatus()
    {
        Debug.Log("=== 🎵 DEBUG AUDIO MENU ===");

        if (audioManager != null)
        {
            Debug.Log($"✅ AudioManager trovato: {audioManager.gameObject.name}");
            Debug.Log($"🎵 Musica del Menu assegnata: {menuMusic?.name ?? "Nessuna"}");
            Debug.Log($"🎵 Musica attuale: {audioManager.GetCurrentMusic()?.name ?? "Nessuna"}");
            Debug.Log($"▶️ In riproduzione: {audioManager.IsPlayingMusic()}");
            Debug.Log($"🔄 Crossfade in corso: {audioManager.IsFading()}");
            Debug.Log($"🔊 Volume Master: {audioManager.masterVolume}");
            Debug.Log($"🔊 Volume Music: {audioManager.musicVolume}");
            Debug.Log($"🔊 Volume SFX: {audioManager.sfxVolume}");

            DebugAudioSourcesViaReflection();
        }
        else
        {
            Debug.LogError("❌ AudioManager non trovato!");

            AudioSource[] allSources = FindObjectsOfType<AudioSource>();
            Debug.Log($"🔍 Trovate {allSources.Length} AudioSource in scena:");
            foreach (AudioSource source in allSources)
            {
                if (source.isPlaying)
                {
                    Debug.Log($"🔊 PLAYING: {source.gameObject.name} - {source.clip?.name ?? "No Clip"} - Volume: {source.volume}");
                }
            }
        }
    }

    /// <summary>
    /// Debug dei sorgenti audio tramite reflection
    /// </summary>
    private void DebugAudioSourcesViaReflection()
    {
        try
        {
            var musicSourceField = audioManager.GetType().GetField("musicSource",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var musicSource2Field = audioManager.GetType().GetField("musicSource2",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (musicSourceField != null)
            {
                AudioSource musicSource = (AudioSource)musicSourceField.GetValue(audioManager);
                if (musicSource != null)
                {
                    Debug.Log($"🎵 MusicSource 1: Clip={musicSource.clip?.name}, Playing={musicSource.isPlaying}, Volume={musicSource.volume}");
                }
            }

            if (musicSource2Field != null)
            {
                AudioSource musicSource2 = (AudioSource)musicSource2Field.GetValue(audioManager);
                if (musicSource2 != null)
                {
                    Debug.Log($"🎵 MusicSource 2: Clip={musicSource2.clip?.name}, Playing={musicSource2.isPlaying}, Volume={musicSource2.volume}");
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"⚠️ Impossibile accedere ai MusicSource privati: {e.Message}");
        }
    }

    [ContextMenu("Forza Stop Audio Completo")]
    public void ForceCompleteAudioStop()
    {
        Debug.Log("🔇 FORZA STOP AUDIO COMPLETO");

        AudioSource[] allSources = FindObjectsOfType<AudioSource>();
        int stoppedCount = 0;
        foreach (AudioSource source in allSources)
        {
            if (source.isPlaying)
            {
                source.Stop();
                stoppedCount++;
            }
        }

        AudioListener.pause = true;
        StartCoroutine(ResetAudioListener());

        Debug.Log($"✅ Fermate {stoppedCount}/{allSources.Length} sorgenti audio");
    }

    /// <summary>
    /// Resetta lo stato di AudioListener
    /// </summary>
    private IEnumerator ResetAudioListener()
    {
        yield return null;
        AudioListener.pause = false;
    }

    [ContextMenu("Debug Stato Salvataggi")]
    public void DebugSaveState()
    {
        Debug.Log("=== 💾 DEBUG STATO SALVATAGGI ===");

        // Controlla salvataggio persistente
        string savePath = System.IO.Path.Combine(Application.persistentDataPath, "save1.json");
        bool hasSave = System.IO.File.Exists(savePath);
        Debug.Log($"Salvataggio persistente (save1.json): {hasSave}");

        if (hasSave)
        {
            try
            {
                string json = System.IO.File.ReadAllText(savePath);
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data != null)
                {
                    Debug.Log($"• Scene: {data.currentSceneName}");
                    Debug.Log($"• Missioni salvate: {data.quests?.Count ?? 0}");
                    Debug.Log($"• Oggetti inventario: {data.playerInventory?.items?.Count ?? 0}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Errore lettura salvataggio: {e.Message}");
            }
        }

        // Controlla file temporanei
        string tempPath = System.IO.Path.Combine(Application.persistentDataPath, "quest_temp.json");
        bool hasTemp = System.IO.File.Exists(tempPath);
        Debug.Log($"File temporaneo (quest_temp.json): {hasTemp}");

        // Controlla manager
        if (GameSaveManager.Instance != null)
        {
            Debug.Log($"✅ GameSaveManager presente");
        }

        if (QuestManager.Instance != null)
        {
            Debug.Log($"✅ QuestManager presente: {QuestManager.Instance.GetActiveQuests().Count} attive");
        }
    }

    [ContextMenu("Pulisci File Temporanei")]
    public void CleanTempFiles()
    {
        Debug.Log("🧹 Pulizia file temporanei...");
        CleanTemporaryQuestFiles();
    }

    // ===================================
    // PUBLIC METHODS - UTILITIES
    // ===================================

    /// <summary>
    /// Restituisce l'istanza di AudioManager
    /// </summary>
    /// <returns>Riferimento all'AudioManager o null</returns>
    public AudioManager GetAudioManager()
    {
        return audioManager;
    }

    // ===================================
    // UNITY LIFECYCLE - ONDESTROY
    // ===================================

    /// <summary>
    /// Pulizia alla distruzione del componente
    /// </summary>
    private void OnDestroy()
    {
        Debug.Log("🗑️ InicialMenuController distrutto");
        isChangingScene = false;
    }
}