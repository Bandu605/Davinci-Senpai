// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/Lever.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

public class LeverInteractable : BaseInteractable
{
    // -------------------------------------------------------------------------------------
    // SEZIONE CONFIGURAZIONE
    // -------------------------------------------------------------------------------------

    [Header("Lever Configuration")]
    [SerializeField] private int leverId = 0;                    // ID univoco per identificare la leva nel sistema
    [SerializeField] private bool startActivated = false;        // Stato iniziale della leva all'avvio
    [SerializeField] private bool correctState = true;          // Stato considerato "corretto" per il puzzle

    [Header("Animator Settings")]
    [SerializeField] private Animator leverAnimator;            // Riferimento all'Animator che controlla l'animazione
    [SerializeField] private string leverUpBool = "LeverUp";    // Nome del parametro bool nell'Animator

    [Header("Audio Settings")]
    [SerializeField] private AudioClip leverSound;              // Suono generico per l'interazione
    [SerializeField] private AudioClip leverActivateSound;      // Suono specifico per attivazione
    [SerializeField] private AudioClip leverDeactivateSound;    // Suono specifico per disattivazione
    [SerializeField] private AudioClip leverErrorSound;         // Suono per stato errato
    [SerializeField] private float leverVolume = 0.8f;          // Volume base per i suoni della leva

    // -------------------------------------------------------------------------------------
    // VARIABILI PRIVATE
    // -------------------------------------------------------------------------------------

    private bool isActivated = false;                           // Stato corrente della leva
    private bool parameterExists = false;                       // Flag che indica se il parametro animator esiste

    // -------------------------------------------------------------------------------------
    // EVENTI PUBBLICI
    // -------------------------------------------------------------------------------------

    public System.Action<LeverInteractable> OnLeverStateChanged; // Evento invocato quando lo stato della leva cambia

    // -------------------------------------------------------------------------------------
    // PROPRIETÀ PUBBLICHE (sola lettura)
    // -------------------------------------------------------------------------------------

    public int LeverId => leverId;                               // Getter pubblico per l'ID della leva
    public bool IsActivated => isActivated;                     // Getter pubblico per lo stato di attivazione
    public bool CorrectState => correctState;                   // Getter pubblico per lo stato corretto

    // -------------------------------------------------------------------------------------
    // METODI UNITY
    // -------------------------------------------------------------------------------------

    /// <summary>
    /// Inizializza la leva, configura animazioni e stato iniziale
    /// </summary>
    protected override void Start()
    {
        base.Start();

        Debug.Log($"🎛️ [START] Lever initializing: {gameObject.name} (ID: {leverId})");

        // Cerca automaticamente l'Animator se non assegnato manualmente
        if (leverAnimator == null)
        {
            leverAnimator = GetComponent<Animator>();
        }

        // Verifica esistenza del parametro nell'Animator
        if (leverAnimator != null)
        {
            parameterExists = CheckParameterExists(leverUpBool);
            Debug.Log($"📋 Parameter '{leverUpBool}' exists: {parameterExists}");

            // Log di errore dettagliato se il parametro non esiste
            if (!parameterExists)
            {
                Debug.LogError($"❌ PARAMETER '{leverUpBool}' NOT FOUND IN ANIMATOR!");
                Debug.Log("Available parameters:");
                foreach (var param in leverAnimator.parameters)
                {
                    Debug.Log($"  - {param.name} (Type: {param.type})");
                }
            }
        }

        // Imposta lo stato iniziale
        isActivated = startActivated;

        // Sincronizza lo stato con l'animator
        if (leverAnimator != null && parameterExists)
        {
            leverAnimator.SetBool(leverUpBool, isActivated);
            Debug.Log($"🎬 Initial parameter '{leverUpBool}' set to: {isActivated}");
        }

        // Aggiorna il testo di interazione UI
        UpdateInteractionText();

        Debug.Log($"🎛️ [START COMPLETE] Lever initialized: {gameObject.name} (ID: {leverId})");
    }

    /// <summary>
    /// Verifica se un parametro booleano esiste nell'Animator
    /// </summary>
    /// <param name="paramName">Nome del parametro da verificare</param>
    /// <returns>True se il parametro esiste ed è di tipo bool</returns>
    private bool CheckParameterExists(string paramName)
    {
        if (leverAnimator == null) return false;

        // Scansiona tutti i parametri dell'Animator
        foreach (var param in leverAnimator.parameters)
        {
            if (param.name == paramName && param.type == AnimatorControllerParameterType.Bool)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Metodo principale di interazione chiamato dal player
    /// </summary>
    public override void Interact()
    {
        Debug.Log($"🎛️ [INTERACT] Lever: {gameObject.name} (ID: {leverId})");

        // Cambia stato della leva
        ToggleLever();

        // Invoca eventi per notificare il cambiamento
        OnInteract?.Invoke();
        OnLeverStateChanged?.Invoke(this);
    }

    /// <summary>
    /// Alterna lo stato della leva (attivato/disattivato)
    /// </summary>
    private void ToggleLever()
    {
        bool previousState = isActivated;
        isActivated = !isActivated;  // Inverte lo stato

        // Aggiorna animazione se il parametro esiste
        if (leverAnimator != null && parameterExists)
        {
            leverAnimator.SetBool(leverUpBool, isActivated);
            Debug.Log($"🎬 Parameter '{leverUpBool}' set to: {isActivated}");
            leverAnimator.Update(0.01f);  // Forza aggiornamento immediato
        }
        else if (leverAnimator != null && !parameterExists)
        {
            Debug.LogError($"❌ CANNOT SET PARAMETER - '{leverUpBool}' NOT FOUND!");
        }

        // Riproduce suono appropriato
        PlayLeverSound(previousState, isActivated);

        // Aggiorna UI e log
        UpdateInteractionText();
        Debug.Log($"🎛️ Lever {(isActivated ? "activated" : "deactivated")}");
    }

    // -------------------------------------------------------------------------------------
    // SISTEMA AUDIO
    // -------------------------------------------------------------------------------------

    /// <summary>
    /// Riproduce il suono appropriato in base alla transizione di stato
    /// </summary>
    /// <param name="previousState">Stato precedente della leva</param>
    /// <param name="newState">Nuovo stato della leva</param>
    private void PlayLeverSound(bool previousState, bool newState)
    {
        // PRIORITÀ 1: Suono specifico di attivazione
        if (newState && leverActivateSound != null)
        {
            AudioManager.instance.PlaySFX(leverActivateSound, leverVolume);
            Debug.Log($"🔊 Playing lever activate sound: {leverActivateSound.name}");
            return;
        }

        // PRIORITÀ 2: Suono specifico di disattivazione
        if (!newState && leverDeactivateSound != null)
        {
            AudioManager.instance.PlaySFX(leverDeactivateSound, leverVolume);
            Debug.Log($"🔊 Playing lever deactivate sound: {leverDeactivateSound.name}");
            return;
        }

        // PRIORITÀ 3: Suono generico
        if (leverSound != null)
        {
            AudioManager.instance.PlaySFX(leverSound, leverVolume);
            Debug.Log($"🔊 Playing generic lever sound: {leverSound.name}");
        }
        else
        {
            // PRIORITÀ 4: Fallback al database AudioManager
            string soundName = newState ? "lever_activate" : "lever_deactivate";
            AudioManager.instance.PlaySFX(soundName);
            Debug.Log($"🔊 Playing database lever sound: {soundName}");
        }
    }

    /// <summary>
    /// Riproduce suono per stato corretto del puzzle
    /// </summary>
    public void PlayCorrectStateSound()
    {
        AudioManager.instance.PlaySFX("puzzle_correct");
        Debug.Log("🔊 Playing correct state sound");
    }

    /// <summary>
    /// Riproduce suono per stato errato del puzzle
    /// </summary>
    public void PlayWrongStateSound()
    {
        if (leverErrorSound != null)
        {
            AudioManager.instance.PlaySFX(leverErrorSound, leverVolume);
        }
        else
        {
            AudioManager.instance.PlaySFX("ui_error");
        }
        Debug.Log("🔊 Playing wrong state sound");
    }

    /// <summary>
    /// Riproduce suono per leva bloccata/non interagibile
    /// </summary>
    public void PlayLockedSound()
    {
        AudioManager.instance.PlaySFX("lever_locked");
        Debug.Log("🔊 Playing locked lever sound");
    }

    // -------------------------------------------------------------------------------------
    // GESTIONE UI E STATO
    // -------------------------------------------------------------------------------------

    /// <summary>
    /// Aggiorna il testo di interazione mostrato al player
    /// </summary>
    private void UpdateInteractionText()
    {
        string stateText = isActivated ? "Deactivate" : "Activate";
        SetInteractionText($"{stateText} Lever (E)");
    }

    /// <summary>
    /// Imposta lo stato della leva da codice esterno
    /// </summary>
    /// <param name="activated">Nuovo stato da impostare</param>
    public void SetLeverState(bool activated)
    {
        // Esce se lo stato è già quello richiesto
        if (isActivated == activated) return;

        isActivated = activated;

        // Aggiorna animazione
        if (leverAnimator != null && parameterExists)
        {
            leverAnimator.SetBool(leverUpBool, activated);
        }

        // Riproduce suono di transizione
        PlayLeverSound(!activated, activated);

        // Aggiorna UI e notifica cambiamento
        UpdateInteractionText();
        OnLeverStateChanged?.Invoke(this);
    }

    /// <summary>
    /// Attiva la leva (wrapper per SetLeverState(true))
    /// </summary>
    public void ActivateLever()
    {
        SetLeverState(true);
    }

    /// <summary>
    /// Disattiva la leva (wrapper per SetLeverState(false))
    /// </summary>
    public void DeactivateLever()
    {
        SetLeverState(false);
    }

    /// <summary>
    /// Riporta la leva allo stato iniziale configurato
    /// </summary>
    public void ResetLever()
    {
        bool wasActivated = isActivated;
        isActivated = startActivated;

        // Ripristina animazione
        if (leverAnimator != null && parameterExists)
        {
            leverAnimator.SetBool(leverUpBool, startActivated);
        }

        // Riproduce suono di reset solo se c'è stato un cambiamento
        if (wasActivated != startActivated)
        {
            AudioManager.instance.PlaySFX("ui_reset");
        }

        UpdateInteractionText();
    }

    // -------------------------------------------------------------------------------------
    // METODI DI DEBUG (accessibili via ContextMenu in Unity)
    // -------------------------------------------------------------------------------------

    [ContextMenu("Toggle Lever")]
    public void DebugToggleLever()
    {
        ToggleLever();
    }

    [ContextMenu("Test Activate Sound")]
    public void TestActivateSound()
    {
        if (leverActivateSound != null)
        {
            AudioManager.instance.PlaySFX(leverActivateSound, leverVolume);
        }
        else
        {
            AudioManager.instance.PlaySFX("lever_activate");
        }
    }

    [ContextMenu("Test Deactivate Sound")]
    public void TestDeactivateSound()
    {
        if (leverDeactivateSound != null)
        {
            AudioManager.instance.PlaySFX(leverDeactivateSound, leverVolume);
        }
        else
        {
            AudioManager.instance.PlaySFX("lever_deactivate");
        }
    }

    [ContextMenu("Test Correct Sound")]
    public void TestCorrectSound()
    {
        PlayCorrectStateSound();
    }

    [ContextMenu("Test Error Sound")]
    public void TestErrorSound()
    {
        PlayWrongStateSound();
    }

    [ContextMenu("Debug Lever State")]
    public void DebugLeverState()
    {
        Debug.Log($"=== 🎛️ LEVER DEBUG: {gameObject.name} ===");
        Debug.Log($"Lever ID: {leverId}");
        Debug.Log($"Is Activated: {isActivated}");
        Debug.Log($"Parameter Exists: {parameterExists}");
        Debug.Log($"Has Animator: {leverAnimator != null}");

        if (leverAnimator != null)
        {
            if (parameterExists)
            {
                Debug.Log($"Parameter '{leverUpBool}': {leverAnimator.GetBool(leverUpBool)}");
            }
            else
            {
                Debug.LogError($"❌ PARAMETER '{leverUpBool}' NOT FOUND!");
                Debug.Log("Available parameters:");
                foreach (var param in leverAnimator.parameters)
                {
                    Debug.Log($"  - {param.name} (Type: {param.type})");
                }
            }
        }
    }

    // -------------------------------------------------------------------------------------
    // METODI UNITY - CICLO DI VITA
    // -------------------------------------------------------------------------------------

    /// <summary>
    /// Pulizia risorse quando l'oggetto viene distrutto
    /// </summary>
    private void OnDestroy()
    {
        // 🔇 PULIZIA: Notifica che il lever viene distrutto
        Debug.Log($"🔇 Lever {gameObject.name} (ID: {leverId}) destroyed");
    }
}