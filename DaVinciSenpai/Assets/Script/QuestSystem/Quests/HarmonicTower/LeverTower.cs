// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/LeverTower.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Tower specializzata che utilizza leve interattive come meccanismo di risoluzione.
/// Estende HarmonicTower per implementare puzzle basati su combinazioni di stati delle leve.
/// </summary>
/// <remarks>
/// Puzzle features:
/// - Sistema di leve configurabili con stati corretti predefiniti
/// - Supporto per attivazione simultanea opzionale con timer
/// - Feedback visivo tramite fiamme di attivazione
/// - Sistema audio completo con suoni specifici per ogni azione
/// </remarks>
public class LeverTower : HarmonicTower
{
    // ===================================
    // SERIALIZED FIELDS - LEVER CONFIGURATION
    // ===================================

    [Header("Lever Tower Configuration")]
    [Tooltip("Array di leve interattive nella torre")]
    [SerializeField] private LeverInteractable[] towerLevers;

    [Tooltip("Stati corretti per ogni lever (true=attivo, false=disattivo)")]
    [SerializeField] private bool[] correctLeverState = { true, false, true, false };

    [Tooltip("Fiamme visive che si attivano quando la torre è risolta")]
    [SerializeField] private GameObject[] activationFlames;

    // ===================================
    // SERIALIZED FIELDS - LEVER SETTINGS
    // ===================================

    [Header("Lever Settings")]
    [Tooltip("Se true, richiede l'attivazione simultanea di tutte le leve entro una finestra temporale")]
    [SerializeField] private bool requireSimultaneousActivation = false;

    [Tooltip("Finestra temporale in secondi per l'attivazione simultanea")]
    [SerializeField] private float simultaneousTimeWindow = 3f;

    // ===================================
    // SERIALIZED FIELDS - AUDIO FEEDBACK
    // ===================================

    [Header("Audio Feedback")]
    [Tooltip("Suono riprodotto quando una lever cambia stato")]
    [SerializeField] private AudioClip leverSound;

    [Tooltip("Suono riprodotto quando tutte le leve sono nella posizione corretta")]
    [SerializeField] private AudioClip correctSound;

    [Tooltip("Suono riprodotto quando le leve non sono nella posizione corretta")]
    [SerializeField] private AudioClip incorrectSound;

    [Tooltip("Suono riprodotto all'inizio della finestra di attivazione simultanea")]
    [SerializeField] private AudioClip simultaneousStartSound;

    [Tooltip("Volume base per i suoni delle leve")]
    [SerializeField] private float leverVolume = 0.8f;

    // ===================================
    // PRIVATE FIELDS - STATE MANAGEMENT
    // ===================================

    private float simultaneousTimer = 0f;                    // Timer per attivazione simultanea
    private bool simultaneousCheckActive = false;            // Flag attivazione simultanea in corso
    private List<int> activatedLevers = new List<int>();    // Lista leve attivate nella finestra temporale

    // ===================================
    // UNITY LIFECYCLE - START (OVERRIDE)
    // ===================================

    /// <summary>
    /// Inizializzazione della LeverTower con setup leve e configurazione
    /// </summary>
    protected override void Start()
    {
        base.Start(); // Chiama l'inizializzazione della classe base
        InitializeLevers();
        SetFlamesActive(false);

        Debug.Log($"🎛️ LeverTower initialized. Levers: {towerLevers.Length}, Correct state: {string.Join(", ", correctLeverState)}");
    }

    // ===================================
    // UNITY LIFECYCLE - UPDATE
    // ===================================

    /// <summary>
    /// Gestione del timer per l'attivazione simultanea
    /// </summary>
    private void Update()
    {
        if (requireSimultaneousActivation && simultaneousCheckActive)
        {
            simultaneousTimer -= Time.deltaTime;

            // 🔊 SUONO TIMER SCADENZA (feedback uditivo)
            if (simultaneousTimer <= 1f && !AudioManager.instance.HasSFX("timer_warning"))
            {
                AudioManager.instance.PlaySFX("timer_warning");
            }

            if (simultaneousTimer <= 0f)
            {
                simultaneousCheckActive = false;
                activatedLevers.Clear();

                // 🔊 SUONO TEMPO SCADUTO
                AudioManager.instance.PlaySFX("time_out");
                Debug.Log("⏰ Simultaneous activation time window expired!");

                CheckLeverStates();
            }
        }
    }

    // ===================================
    // INITIALIZATION METHODS
    // ===================================

    /// <summary>
    /// Inizializza le leve e configura i listener per gli eventi di stato
    /// </summary>
    private void InitializeLevers()
    {
        foreach (LeverInteractable lever in towerLevers)
        {
            if (lever != null)
            {
                lever.OnLeverStateChanged += OnLeverStateChanged;
            }
        }
    }

    // ===================================
    // LEVER EVENT HANDLERS
    // ===================================

    /// <summary>
    /// Callback chiamata quando lo stato di una lever cambia
    /// </summary>
    /// <param name="lever">Lever che ha cambiato stato</param>
    private void OnLeverStateChanged(LeverInteractable lever)
    {
        int leverIndex = System.Array.IndexOf(towerLevers, lever);

        // 🔊 SUONO LEVER - usa il metodo dell'interactor se disponibile, altrimenti usa AudioManager
        if (lever != null)
        {
            // L'interactor già gestisce i suoni, qui aggiungiamo suoni aggiuntivi della torre
            PlayLeverTowerSound(leverIndex);
        }

        if (requireSimultaneousActivation)
        {
            HandleSimultaneousActivation(leverIndex, lever.IsActivated);
        }
        else
        {
            CheckLeverStates();
        }
    }

    /// <summary>
    /// Gestisce la logica di attivazione simultanea
    /// </summary>
    /// <param name="leverIndex">Indice della lever cambiata</param>
    /// <param name="isActivated">Nuovo stato della lever</param>
    private void HandleSimultaneousActivation(int leverIndex, bool isActivated)
    {
        if (isActivated)
        {
            if (!activatedLevers.Contains(leverIndex))
            {
                activatedLevers.Add(leverIndex);

                // 🔊 SUONO INIZIO FINESTRA TEMPO (primo lever attivato)
                if (activatedLevers.Count == 1)
                {
                    AudioManager.instance.PlaySFX("simultaneous_start");
                    Debug.Log("⏰ Simultaneous activation started!");
                }
            }

            simultaneousCheckActive = true;
            simultaneousTimer = simultaneousTimeWindow;
        }
        else
        {
            activatedLevers.Remove(leverIndex);
        }
    }

    // ===================================
    // PUZZLE LOGIC METHODS
    // ===================================

    /// <summary>
    /// Verifica se tutte le leve sono nello stato corretto
    /// </summary>
    private void CheckLeverStates()
    {
        bool allCorrect = true;

        for (int i = 0; i < towerLevers.Length; i++)
        {
            if (i < correctLeverState.Length && towerLevers[i] != null)
            {
                if (towerLevers[i].IsActivated != correctLeverState[i])
                {
                    allCorrect = false;
                    break;
                }
            }
        }

        if (allCorrect)
        {
            OnLeversCorrect();
        }
        else if (!IsFixed)
        {
            // 🔊 SUONO STATO ERRATO (solo se non già fissata)
            PlayTowerSound(incorrectSound, "puzzle_incorrect");
        }
    }

    /// <summary>
    /// Chiamato quando tutte le leve sono nello stato corretto
    /// </summary>
    private void OnLeversCorrect()
    {
        Debug.Log("✅ LEVERS CORRECT! Tower activated!");

        SetFlamesActive(true);

        // 🔊 SUONO SUCCESSO LEVER
        PlayTowerSound(correctSound, "puzzle_solved");

        // 🔊 SUONO FIAMME ATTIVAZIONE
        foreach (GameObject flame in activationFlames)
        {
            if (flame != null)
            {
                AudioManager.instance.PlaySoundEffect3D("flame_ignite", flame.transform.position);
            }
        }

        // ✅ CORREZIONE: Chiama SOLO FixTower() che gestirà la notifica
        if (!IsFixed)
        {
            FixTower(); // Questo già chiama OnTowerFixed?.Invoke(this)
        }
    }

    // ===================================
    // TOWER FIXING METHODS (OVERRIDE)
    // ===================================

    /// <summary>
    /// Fissa la torre quando il puzzle è risolto
    /// </summary>
    protected override void FixTower()
    {
        if (isFixed) return; // Evita duplicati

        base.FixTower(); // ✅ Chiama il metodo base che gestisce audio e notifica

        // 🔊 SUONO ATTIVAZIONE TORRE SPECIFICA
        AudioManager.instance.PlaySFX("lever_tower_activated");

        // Reset sistema simultaneo
        simultaneousCheckActive = false;
        activatedLevers.Clear();
    }

    /// <summary>
    /// Forza la risoluzione della torre (debug/testing)
    /// </summary>
    public override void ForceFixTower()
    {
        if (IsFixed) return;

        Debug.Log("🔧 FORCE FIXING LEVER TOWER");

        // Imposta tutti i lever nello stato corretto
        for (int i = 0; i < towerLevers.Length && i < correctLeverState.Length; i++)
        {
            if (towerLevers[i] != null)
            {
                if (correctLeverState[i])
                {
                    towerLevers[i].ActivateLever();
                }
                else
                {
                    towerLevers[i].DeactivateLever();
                }
            }
        }

        SetFlamesActive(true);

        // Suoni di attivazione
        PlayTowerSound(correctSound, "puzzle_solved");

        // CHIAMA IL METODO DELLA CLASSE BASE
        base.ForceFixTower();
    }

    // ===================================
    // AUDIO METHODS
    // ===================================

    /// <summary>
    /// Riproduce suoni specifici per le leve della torre
    /// </summary>
    /// <param name="leverIndex">Indice della lever</param>
    private void PlayLeverTowerSound(int leverIndex)
    {
        // Suono per lever specifico nella torre
        string leverSoundName = $"lever_{leverIndex + 1}";
        if (AudioManager.instance.HasSFX(leverSoundName))
        {
            AudioManager.instance.PlaySFX(leverSoundName);
        }
        else if (leverSound != null)
        {
            AudioManager.instance.PlaySFX(leverSound, leverVolume * 0.8f);
        }

        Debug.Log($"🔊 Lever tower sound for lever {leverIndex}");
    }

    /// <summary>
    /// Riproduce suoni della torre con fallback a nomi standard
    /// </summary>
    private void PlayTowerSound(AudioClip clip, string fallbackSoundName)
    {
        if (clip != null)
        {
            AudioManager.instance.PlaySFX(clip, leverVolume);
        }
        else
        {
            AudioManager.instance.PlaySFX(fallbackSoundName);
        }
    }

    // ===================================
    // VISUAL METHODS
    // ===================================

    /// <summary>
    /// Attiva/disattiva le fiamme visive della torre
    /// </summary>
    /// <param name="active">Stato di attivazione</param>
    private void SetFlamesActive(bool active)
    {
        foreach (GameObject flame in activationFlames)
        {
            if (flame != null)
            {
                flame.SetActive(active);
            }
        }
    }

    // ===================================
    // DEBUG METHODS (CONTEXT MENU)
    // ===================================

    [ContextMenu("Test Correct Levers")]
    public void TestCorrectLevers()
    {
        Debug.Log("🧪 Testing correct lever configuration...");

        for (int i = 0; i < towerLevers.Length && i < correctLeverState.Length; i++)
        {
            if (towerLevers[i] != null)
            {
                if (correctLeverState[i])
                {
                    towerLevers[i].ActivateLever();
                }
                else
                {
                    towerLevers[i].DeactivateLever();
                }
            }
        }

        CheckLeverStates();
    }

    [ContextMenu("Test Incorrect Levers")]
    public void TestIncorrectLevers()
    {
        Debug.Log("🧪 Testing incorrect lever configuration...");

        for (int i = 0; i < towerLevers.Length && i < correctLeverState.Length; i++)
        {
            if (towerLevers[i] != null)
            {
                // Imposta lo stato opposto a quello corretto
                if (!correctLeverState[i])
                {
                    towerLevers[i].ActivateLever();
                }
                else
                {
                    towerLevers[i].DeactivateLever();
                }
            }
        }

        CheckLeverStates();
    }

    [ContextMenu("Test Correct Sound")]
    public void TestCorrectSound()
    {
        PlayTowerSound(correctSound, "puzzle_solved");
    }

    [ContextMenu("Test Incorrect Sound")]
    public void TestIncorrectSound()
    {
        PlayTowerSound(incorrectSound, "puzzle_incorrect");
    }

    [ContextMenu("Reset Levers")]
    public void ResetLevers()
    {
        foreach (LeverInteractable lever in towerLevers)
        {
            if (lever != null)
            {
                lever.ResetLever();
            }
        }

        SetFlamesActive(false);
        simultaneousCheckActive = false;
        activatedLevers.Clear();

        // 🔊 SUONO RESET
        AudioManager.instance.PlaySFX("ui_reset");

        Debug.Log("🔄 All levers reset");
    }

    [ContextMenu("Auto Find Levers")]
    public void AutoFindLevers()
    {
        LeverInteractable[] foundLevers = FindObjectsOfType<LeverInteractable>();
        towerLevers = foundLevers;
        Debug.Log($"🔍 Found {towerLevers.Length} levers in scene");

        correctLeverState = new bool[towerLevers.Length];
        for (int i = 0; i < towerLevers.Length; i++)
        {
            correctLeverState[i] = towerLevers[i].CorrectState;
        }
    }

    [ContextMenu("Debug Lever States")]
    public void DebugLeverStates()
    {
        Debug.Log("=== 🎛️ LEVER TOWER DEBUG ===");
        for (int i = 0; i < towerLevers.Length; i++)
        {
            if (towerLevers[i] != null)
            {
                string state = towerLevers[i].IsActivated ? "ACTIVATED" : "DEACTIVATED";
                string correct = towerLevers[i].IsActivated == correctLeverState[i] ? "✅" : "❌";
                Debug.Log($"Lever {i}: {state} {correct} (Should be: {correctLeverState[i]})");
            }
        }
        Debug.Log($"Tower Fixed: {IsFixed}");
        Debug.Log($"Simultaneous Active: {simultaneousCheckActive}, Time Left: {simultaneousTimer:F1}s");
        Debug.Log($"Activated Levers: {string.Join(", ", activatedLevers)}");
    }

    // ===================================
    // CLEANUP METHODS (OVERRIDE)
    // ===================================

    /// <summary>
    /// Pulizia alla distruzione del componente
    /// </summary>
    protected override void OnDestroy()
    {
        base.OnDestroy();

        // Rimuovi i listener dagli eventi
        foreach (LeverInteractable lever in towerLevers)
        {
            if (lever != null)
            {
                lever.OnLeverStateChanged -= OnLeverStateChanged;
            }
        }

        Debug.Log($"🔇 LeverTower {gameObject.name} destroyed and cleaned up");
    }
}