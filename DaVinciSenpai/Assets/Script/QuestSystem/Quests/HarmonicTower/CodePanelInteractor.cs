// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/CodePanelInteractor.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

public class CodePanelInteractor : BaseInteractable
{
    [SerializeField] private CodeTower codeTower;

    [Header("Audio Settings")]
    [SerializeField] private AudioClip panelOpenSound;
    [SerializeField] private AudioClip panelCloseSound;
    [SerializeField] private AudioClip panelInteractSound;
    [SerializeField] private float interactVolume = 0.8f;

    protected override void Start()
    {
        base.Start();
        SetInteractionText("Use Code Panel (E)");

        // 🔧 Riferimento automatico al CodeTower nel genitore se non assegnato
        if (codeTower == null)
        {
            codeTower = GetComponentInParent<CodeTower>();
        }

        // 🔊 Log informativo per suoni non assegnati
        if (panelOpenSound == null)
        {
            Debug.Log("🔊 Panel open sound not assigned - will use database sound if available");
        }
    }

    public override void Interact()
    {
        // 🔊 Riproduzione suono di interazione prima dell'apertura UI
        PlayInteractSound();

        if (codeTower != null)
        {
            codeTower.OpenCodePanel();
        }
        else
        {
            Debug.LogError("❌ CodeTower reference not set in CodePanelInteractor");
        }

        OnInteract?.Invoke();
    }

    /// <summary>
    /// Riproduce il suono di interazione con il pannello.
    /// Utilizza un clip specifico se assegnato, altrimenti ricorre al database audio.
    /// </summary>
    private void PlayInteractSound()
    {
        if (panelInteractSound != null)
        {
            PlaySound(panelInteractSound, interactVolume);
            Debug.Log("🔊 Playing panel interact sound");
        }
        else
        {
            // Fallback su suono generico dal database
            PlaySound("ui_interact", interactVolume);
        }
    }

    /// <summary>
    /// Metodo chiamato dal CodeTower quando il pannello viene APERTO.
    /// Gestisce la riproduzione del suono di apertura.
    /// </summary>
    public void OnPanelOpened()
    {
        if (panelOpenSound != null)
        {
            PlaySound(panelOpenSound, interactVolume);
            Debug.Log("🔊 Playing panel open sound");
        }
        else
        {
            PlaySound("ui_open", interactVolume);
        }
    }

    /// <summary>
    /// Metodo chiamato dal CodeTower quando il pannello viene CHIUSO.
    /// Riduce il volume del suono di chiusura per coerenza UX.
    /// </summary>
    public void OnPanelClosed()
    {
        if (panelCloseSound != null)
        {
            PlaySound(panelCloseSound, interactVolume * 0.7f);
            Debug.Log("🔊 Playing panel close sound");
        }
        else
        {
            PlaySound("ui_close", interactVolume * 0.7f);
        }
    }

    /// <summary>
    /// Metodo chiamato quando viene inserito un codice CORRETTO.
    /// Riproduce un suono di successo con volume pieno.
    /// </summary>
    public void OnCodeCorrect()
    {
        PlaySound("puzzle_solved", 1.0f);
        Debug.Log("🔊 Playing code correct sound");
    }

    /// <summary>
    /// Metodo chiamato quando viene inserito un codice ERRATO.
    /// Riproduce un suono di errore con volume leggermente ridotto.
    /// </summary>
    public void OnCodeError()
    {
        PlaySound("ui_error", 0.9f);
        Debug.Log("🔊 Playing code error sound");
    }

    /// <summary>
    /// Metodo chiamato quando viene premuto un tasto del pannello.
    /// Riproduce un suono di feedback tattile a volume moderato.
    /// </summary>
    public void OnButtonPressed()
    {
        PlaySound("ui_button", 0.6f);
    }

    /// <summary>
    /// Metodo centralizzato per riprodurre suoni tramite AudioClip.
    /// Verifica la presenza dell'AudioManager prima della riproduzione.
    /// </summary>
    /// <param name="clip">AudioClip da riprodurre</param>
    /// <param name="volume">Volume di riproduzione (default: 1.0)</param>
    private void PlaySound(AudioClip clip, float volume = 1.0f)
    {
        if (clip != null && AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX(clip, volume);
        }
    }

    /// <summary>
    /// Metodo centralizzato per riprodurre suoni tramite nome identificativo.
    /// Utilizza reflection per chiamare dinamicamente i metodi di AudioManager
    /// in base alla disponibilità delle firme dei metodi.
    /// </summary>
    /// <param name="soundName">Nome del suono nel database audio</param>
    /// <param name="volume">Volume di riproduzione (default: 1.0)</param>
    private void PlaySound(string soundName, float volume = 1.0f)
    {
        if (AudioManager.instance != null)
        {
            // Tentativo di chiamare PlaySFX(string)
            var stringMethod = AudioManager.instance.GetType().GetMethod("PlaySFX", new[] { typeof(string) });
            if (stringMethod != null)
            {
                stringMethod.Invoke(AudioManager.instance, new object[] { soundName });
            }
            else
            {
                // Fallback: chiama PlaySFX(AudioClip, float) se disponibile
                var clipMethod = AudioManager.instance.GetType().GetMethod("PlaySFX", new[] { typeof(AudioClip), typeof(float) });
                if (clipMethod != null)
                {
                    // Recupera l'AudioClip dal database
                    var getClipMethod = AudioManager.instance.GetType().GetMethod("GetSFXClip");
                    if (getClipMethod != null)
                    {
                        AudioClip clip = (AudioClip)getClipMethod.Invoke(AudioManager.instance, new object[] { soundName });
                        if (clip != null)
                        {
                            clipMethod.Invoke(AudioManager.instance, new object[] { clip, volume });
                        }
                        else
                        {
                            Debug.LogWarning($"🔊 Clip not found for: {soundName}");
                        }
                    }
                }
                else
                {
                    Debug.LogError($"❌ No PlaySFX method found in AudioManager for sound: {soundName}");
                }
            }
        }
    }

    // ==================== METODI DI DEBUG (ContextMenu) ====================

    [ContextMenu("Test Interact Sound")]
    public void TestInteractSound()
    {
        PlayInteractSound();
    }

    [ContextMenu("Test Panel Open Sound")]
    public void TestPanelOpenSound()
    {
        OnPanelOpened();
    }

    [ContextMenu("Test Panel Close Sound")]
    public void TestPanelCloseSound()
    {
        OnPanelClosed();
    }

    [ContextMenu("Test Code Correct Sound")]
    public void TestCodeCorrectSound()
    {
        OnCodeCorrect();
    }

    [ContextMenu("Test Code Error Sound")]
    public void TestCodeErrorSound()
    {
        OnCodeError();
    }

    [ContextMenu("Test Button Press Sound")]
    public void TestButtonPressSound()
    {
        OnButtonPressed();
    }

    private void OnEnable()
    {
        Debug.Log($"🔊 CodePanelInteractor ready - AudioManager: {AudioManager.instance != null}");
    }

    private void OnDestroy()
    {
        // 🔇 Eventuale pulizia risorse audio se necessaria
        Debug.Log("🔊 CodePanelInteractor destroyed");
    }
}