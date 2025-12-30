// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/CodeTower.cs
// Version: beta 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using UnityEngine.UIElements;

public class CodeTower : HarmonicTower
{
    // =================== CONFIGURAZIONE TORRE CODICE ===================
    [Header("CODE TOWER CONFIGURATION")]
    [SerializeField] private string correctCode = "1998"; // Codice segreto per sbloccare la torre
    [SerializeField] private GameObject[] activationFlames; // Array di oggetti fiamma da attivare quando la torre è corretta

    // =================== IMPOSTAZIONI UI ===================
    [Header("UI DOCUMENT SETTINGS")]
    [SerializeField] private UIDocument codePanelUIDocument; // Riferimento al documento UI Toolkit
    [SerializeField] private VisualTreeAsset codePanelUXML; // Template UXML per il pannello codice
    [SerializeField] private StyleSheet codePanelUSS; // Stili CSS per il pannello

    // =================== FEEDBACK AUDIO ===================
    [Header("AUDIO FEEDBACK")]
    [SerializeField] private AudioClip buttonPressSound; // Suono quando si preme un bottone numerico
    [SerializeField] private AudioClip correctSound; // Suono quando il codice è corretto
    [SerializeField] private AudioClip errorSound; // Suono quando il codice è errato
    [SerializeField] private AudioClip panelOpenSound; // Suono quando si apre il pannello
    [SerializeField] private AudioClip panelCloseSound; // Suono quando si chiude il pannello
    [SerializeField] private float uiVolume = 0.8f; // Volume base per i suoni UI

    // =================== VARIABILI PRIVATE ===================
    private string currentInput = ""; // Stringa che contiene l'input corrente dell'utente
    private bool uiPanelOpen = false; // Flag che indica se il pannello UI è aperto
    private CodePanelInteractor panelInteractor; // Riferimento all'interactor per feedback aggiuntivi

    // Elementi UI referenziati
    private Label codeDisplayLabel; // Label che mostra il codice inserito
    private Button submitButton; // Bottone per inviare il codice
    private Button clearButton; // Bottone per cancellare l'input

    // =================== METODI UNITY ===================

    /// <summary>
    /// Inizializzazione della torre codice
    /// </summary>
    protected override void Start()
    {
        base.Start(); // Chiama lo Start della classe base HarmonicTower

        // Trova il componente CodePanelInteractor per gestire i feedback audio/vibrazioni
        panelInteractor = GetComponentInChildren<CodePanelInteractor>();
        if (panelInteractor == null)
        {
            Debug.LogWarning("⚠️ CodePanelInteractor non trovato - feedback audio limitato");
        }

        InitializeUI(); // Inizializza l'interfaccia utente
        SetFlamesActive(false); // Disattiva tutte le fiamme inizialmente
        Debug.Log($"💻 CodeTower inizializzato. Codice corretto: {correctCode}");
    }

    /// <summary>
    /// Update frame per gestire input globali (es. ESC per chiudere il pannello)
    /// </summary>
    private void Update()
    {
        // Se il pannello è aperto e l'utente preme ESC, chiudi il pannello
        if (uiPanelOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseCodePanel();
        }
    }

    // =================== INIZIALIZZAZIONE UI ===================

    /// <summary>
    /// Inizializza l'interfaccia utente usando UI Toolkit
    /// </summary>
    private void InitializeUI()
    {
        // Controllo di sicurezza: verifica che il UIDocument sia assegnato
        if (codePanelUIDocument == null)
        {
            Debug.LogError("❌ UIDocument non assegnato a CodeTower!");
            return;
        }

        var root = codePanelUIDocument.rootVisualElement;
        root.Clear(); // Pulisce eventuali elementi preesistenti

        // Carica il template UXML se assegnato
        if (codePanelUXML != null)
        {
            codePanelUXML.CloneTree(root);
        }
        else
        {
            Debug.LogError("❌ CodePanel UXML non assegnato!");
            return;
        }

        // Aggiunge gli stili USS se disponibili
        if (codePanelUSS != null)
        {
            root.styleSheets.Add(codePanelUSS);
        }
        else
        {
            Debug.LogWarning("⚠️ CodePanel USS non assegnato!");
        }

        // Riferimento agli elementi UI tramite query
        codeDisplayLabel = root.Q<Label>("code-display");
        submitButton = root.Q<Button>("submit-button");
        clearButton = root.Q<Button>("clear-button");

        // Configura i bottoni numerici
        SetupNumberButtons(root);

        // Aggiunge gli event handler ai bottoni
        if (submitButton != null)
            submitButton.clicked += OnSubmitPressed;

        if (clearButton != null)
            clearButton.clicked += OnClearPressed;

        // Nasconde il pannello inizialmente e aggiorna la UI
        SetUIVisible(false);
        UpdateUI();

        Debug.Log("💻 CodeTower UI inizializzata");
    }

    /// <summary>
    /// Configura dinamicamente i 10 bottoni numerici (0-9)
    /// </summary>
    /// <param name="root">Elemento radice dell'UI</param>
    private void SetupNumberButtons(VisualElement root)
    {
        for (int i = 0; i <= 9; i++)
        {
            string buttonName = $"button-{i}"; // Nome convenzionale: button-0, button-1, ecc.
            Button button = root.Q<Button>(buttonName);

            if (button != null)
            {
                int numberCopy = i; // Copia per closure (evita problemi di riferimento)
                button.clicked += () => OnNumberButtonPressed(numberCopy);
            }
        }
    }

    // =================== GESTIONE INPUT CODICE ===================

    /// <summary>
    /// Gestisce la pressione di un bottone numerico
    /// </summary>
    /// <param name="number">Numero premuto (0-9)</param>
    private void OnNumberButtonPressed(int number)
    {
        // Controlla se l'input ha raggiunto la lunghezza massima
        if (currentInput.Length >= correctCode.Length) return;

        currentInput += number.ToString(); // Aggiunge il numero alla stringa corrente
        UpdateUI(); // Aggiorna la visualizzazione

        // Riproduce il suono del bottone (priorità al clip specifico, poi al suono generico)
        if (buttonPressSound != null)
        {
            PlayTowerSound(buttonPressSound, uiVolume * 0.7f);
        }
        else
        {
            PlayTowerSound("ui_button", uiVolume * 0.7f);
        }

        // Notifica l'interactor per feedback aggiuntivi (vibrazione, suoni extra)
        panelInteractor?.OnButtonPressed();

        Debug.Log($"💻 Input codice: {currentInput}");
    }

    /// <summary>
    /// Gestisce l'invio del codice (bottone Submit)
    /// </summary>
    private void OnSubmitPressed()
    {
        if (string.IsNullOrEmpty(currentInput)) return; // Ignora input vuoto

        Debug.Log($"💻 Invio codice: {currentInput}");

        // Verifica se il codice è corretto o errato
        if (currentInput == correctCode)
        {
            OnCodeCorrect();
        }
        else
        {
            OnCodeError();
        }
    }

    /// <summary>
    /// Gestisce la pulizia dell'input (bottone Clear)
    /// </summary>
    private void OnClearPressed()
    {
        currentInput = ""; // Resetta l'input
        UpdateUI(); // Aggiorna la visualizzazione

        // Riproduce il suono di pulizia
        if (buttonPressSound != null)
        {
            PlayTowerSound(buttonPressSound, uiVolume * 0.5f);
        }
        else
        {
            PlayTowerSound("ui_button", uiVolume * 0.5f);
        }
    }

    // =================== GESTIONE RISULTATI CODICE ===================

    /// <summary>
    /// Gestisce il caso in cui il codice inserito è CORRETTO
    /// </summary>
    private void OnCodeCorrect()
    {
        Debug.Log("✅ CODICE CORRETTO! Torre attivata!");

        // Riproduce il suono di successo
        if (correctSound != null)
        {
            PlayTowerSound(correctSound, uiVolume);
        }
        else
        {
            PlayTowerSound("puzzle_solved", uiVolume);
        }

        // Notifica l'interactor per feedback aggiuntivi
        panelInteractor?.OnCodeCorrect();

        SetFlamesActive(true); // Attiva le fiamme decorative
        CloseCodePanel(); // Chiude automaticamente il pannello

        // Se la torre non era già stata riparata, chiama il metodo di riparazione
        if (!IsFixed)
        {
            FixTower();
        }

        // Riproduce il suono di attivazione della torre
        PlayTowerSound("tower_activation", 1.0f);
    }

    /// <summary>
    /// Gestisce il caso in cui il codice inserito è ERRATO
    /// </summary>
    private void OnCodeError()
    {
        Debug.Log("❌ Codice errato - riprova");

        // Riproduce il suono di errore
        if (errorSound != null)
        {
            PlayTowerSound(errorSound, uiVolume * 0.9f);
        }
        else
        {
            PlayTowerSound("ui_error", uiVolume * 0.9f);
        }

        // Notifica l'interactor per feedback aggiuntivi
        panelInteractor?.OnCodeError();

        currentInput = ""; // Resetta l'input per un nuovo tentativo
        UpdateUI(); // Aggiorna la visualizzazione
    }

    // =================== GESTIONE UI ===================

    /// <summary>
    /// Aggiorna la visualizzazione del codice nell'UI
    /// </summary>
    private void UpdateUI()
    {
        if (codeDisplayLabel != null)
        {
            // Mostra "INSERISCI CODICE" se l'input è vuoto, altrimenti mostra l'input
            codeDisplayLabel.text = string.IsNullOrEmpty(currentInput) ? "INSERISCI CODICE" : currentInput;
        }
    }

    /// <summary>
    /// Apre il pannello del codice (chiamato dall'interactor)
    /// </summary>
    public void OpenCodePanel()
    {
        SetUIVisible(true); // Mostra l'UI
        UpdateUI(); // Aggiorna la visualizzazione
        LockInputForUI(true); // Blocca l'input di gioco per concentrarsi sull'UI

        // Riproduce il suono di apertura pannello
        if (panelOpenSound != null)
        {
            PlayTowerSound(panelOpenSound, uiVolume);
        }
        else
        {
            PlayTowerSound("ui_open", uiVolume);
        }

        // Notifica l'interactor dell'apertura
        panelInteractor?.OnPanelOpened();

        Debug.Log("💻 Pannello codice aperto");
    }

    /// <summary>
    /// Chiude il pannello del codice
    /// </summary>
    public void CloseCodePanel()
    {
        SetUIVisible(false); // Nasconde l'UI
        LockInputForUI(false); // Sblocca l'input di gioco

        // Riproduce il suono di chiusura pannello
        if (panelCloseSound != null)
        {
            PlayTowerSound(panelCloseSound, uiVolume * 0.7f);
        }
        else
        {
            PlayTowerSound("ui_close", uiVolume * 0.7f);
        }

        // Notifica l'interactor della chiusura
        panelInteractor?.OnPanelClosed();

        Debug.Log("💻 Pannello codice chiuso");
    }

    /// <summary>
    /// Mostra/nasconde l'interfaccia utente
    /// </summary>
    /// <param name="visible">True per mostrare, False per nascondere</param>
    private void SetUIVisible(bool visible)
    {
        uiPanelOpen = visible;
        if (codePanelUIDocument != null)
        {
            // Usa la proprietà display di CSS per mostrare/nascondere
            codePanelUIDocument.rootVisualElement.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    /// <summary>
    /// Blocca/sblocca l'input di gioco quando l'UI è attiva
    /// </summary>
    /// <param name="lockForUI">True per bloccare, False per sbloccare</param>
    private void LockInputForUI(bool lockForUI)
    {
        // Gestione del cursore
        if (lockForUI)
        {
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
        }
        else
        {
            UnityEngine.Cursor.lockState = CursorLockMode.Locked;
            UnityEngine.Cursor.visible = false;
        }

        // Blocco dell'input system personalizzato
        if (InputSystem.Instance != null)
        {
            InputSystem.Instance.LockInput(lockForUI);
            Debug.Log("🎮 InputSystem " + (lockForUI ? "bloccato" : "sbloccato"));
        }

        // Blocco del sistema di camera
        CameraSystem cameraSystem = FindObjectOfType<CameraSystem>();
        if (cameraSystem != null)
        {
            cameraSystem.SetCameraLockForDialogue(lockForUI);
            Debug.Log("📷 CameraSystem " + (lockForUI ? "bloccata per UI" : "sbloccata"));
        }
    }

    // =================== GESTIONE EFFETTI VISIVI ===================

    /// <summary>
    /// Attiva/disattiva le fiamme decorative della torre
    /// </summary>
    /// <param name="active">True per attivare, False per disattivare</param>
    private void SetFlamesActive(bool active)
    {
        foreach (GameObject flame in activationFlames)
        {
            if (flame != null)
            {
                flame.SetActive(active);

                // Quando si attiva, riproduce il suono di accensione fiamma in 3D
                if (active)
                {
                    PlayTowerSound3D("flame_ignite", flame.transform.position, 0.6f);
                }
            }
        }
    }

    // =================== METODI DEBUG ===================

    /// <summary>
    /// DEBUG: Apre il pannello codice (menu contestuale in editor)
    /// </summary>
    [ContextMenu("Apri Pannello Codice")]
    public void DebugOpenPanel()
    {
        OpenCodePanel();
    }

    /// <summary>
    /// DEBUG: Testa il codice corretto (menu contestuale in editor)
    /// </summary>
    [ContextMenu("Test Codice Corretto")]
    public void TestCorrectCode()
    {
        currentInput = correctCode;
        OnSubmitPressed();
    }

    /// <summary>
    /// DEBUG: Testa un codice errato (menu contestuale in editor)
    /// </summary>
    [ContextMenu("Test Codice Errato")]
    public void TestWrongCode()
    {
        currentInput = "0000";
        OnSubmitPressed();
    }

    /// <summary>
    /// DEBUG: Testa il suono del bottone (menu contestuale in editor)
    /// </summary>
    [ContextMenu("Test Suono Bottone")]
    public void TestButtonSound()
    {
        if (buttonPressSound != null)
        {
            PlayTowerSound(buttonPressSound, uiVolume);
        }
        else
        {
            PlayTowerSound("ui_button", uiVolume);
        }
    }

    /// <summary>
    /// DEBUG: Testa il suono di codice corretto (menu contestuale in editor)
    /// </summary>
    [ContextMenu("Test Suono Corretto")]
    public void TestCorrectSound()
    {
        if (correctSound != null)
        {
            PlayTowerSound(correctSound, uiVolume);
        }
        else
        {
            PlayTowerSound("puzzle_solved", uiVolume);
        }
    }

    /// <summary>
    /// DEBUG: Resetta completamente la torre (menu contestuale in editor)
    /// </summary>
    [ContextMenu("Reset Torre")]
    public void ResetTower()
    {
        currentInput = "";
        SetFlamesActive(false);
        UpdateUI();
        CloseCodePanel();

        // Riproduce il suono di reset
        PlayTowerSound("ui_reset", 0.7f);

        Debug.Log("💻 Torre codice resettata");
    }

    // =================== GESTIONE CICLO DI VITA ===================

    /// <summary>
    /// Chiamato quando l'oggetto viene distrutto
    /// </summary>
    protected override void OnDestroy()
    {
        base.OnDestroy();

        // Pulisce l'UI se il pannello era aperto quando la torre viene distrutta
        if (uiPanelOpen)
        {
            CloseCodePanel();
        }
    }

    // =================== METODI AUDIO AVANZATI ===================

    /// <summary>
    /// Overload per riprodurre suoni 3D tramite nome (usando reflection per compatibilità)
    /// </summary>
    /// <param name="soundName">Nome del suono nel database audio</param>
    /// <param name="position">Posizione nello spazio 3D</param>
    /// <param name="volume">Volume del suono (default: 1.0)</param>
    private void PlayTowerSound3D(string soundName, Vector3 position, float volume = 1.0f)
    {
        if (AudioManager.instance != null)
        {
            // Usa reflection per chiamare il metodo PlaySoundEffect3D con parametri stringa
            var method = AudioManager.instance.GetType().GetMethod("PlaySoundEffect3D", new[] { typeof(string), typeof(Vector3) });
            if (method != null)
            {
                method.Invoke(AudioManager.instance, new object[] { soundName, position });
            }
            else
            {
                // Fallback: prova con il metodo che accetta AudioClip
                var clipMethod = AudioManager.instance.GetType().GetMethod("PlaySoundEffect3D", new[] { typeof(AudioClip), typeof(Vector3), typeof(float) });
                if (clipMethod != null)
                {
                    // Prova a ottenere l'AudioClip dal database audio
                    var getClipMethod = AudioManager.instance.GetType().GetMethod("GetSFXClip");
                    if (getClipMethod != null)
                    {
                        AudioClip clip = (AudioClip)getClipMethod.Invoke(AudioManager.instance, new object[] { soundName });
                        if (clip != null)
                        {
                            clipMethod.Invoke(AudioManager.instance, new object[] { clip, position, volume });
                        }
                    }
                }
            }
        }
    }

    // =================== OVERRIDE METODI BASE ===================

    /// <summary>
    /// Ripara forzatamente la torre (override del metodo base)
    /// </summary>
    public override void ForceFixTower()
    {
        if (IsFixed) return; // Se già riparata, esci

        Debug.Log("🔧 FORZATA RIPARAZIONE TORRE CODICE");
        SetFlamesActive(true); // Attiva le fiamme

        // Riproduce il suono di attivazione
        PlayTowerSound("tower_activation", 1.0f);

        // Chiama il metodo base per completare la riparazione
        base.ForceFixTower();
    }
}