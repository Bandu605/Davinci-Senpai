// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/HarmonicTower.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Base component for all Harmonic Towers.
/// Responsibilities:
/// - Manages tower state (fixed / not fixed)
/// - Handles player interaction workflow
/// - Plays SFX for interaction, fixing, activation, errors and progression
/// - Notifies external systems (Quest/Puzzle) when the tower is fixed
/// 
/// NOTE:
/// This class is intended to be inherited and extended by specialized tower implementations.
/// </summary>
public class HarmonicTower : MonoBehaviour
{
    // -----------------------------
    // Tower State
    // -----------------------------

    [Header("Tower State")]
    [SerializeField] protected bool isFixed = false;

    /// <summary>
    /// Public read-only access to the tower fixed state.
    /// </summary>
    public bool IsFixed => isFixed;

    // -----------------------------
    // Audio Settings
    // -----------------------------

    [Header("Audio Settings")]
    [SerializeField] protected AudioClip towerFixSound;          // SFX played when the tower is fixed
    [SerializeField] protected AudioClip towerActivationSound;   // SFX played right after fixing, to emphasize activation
    [SerializeField] protected AudioClip towerInteractSound;      // SFX played when the player interacts (before fixing)
    [SerializeField] protected float towerVolume = 1.0f;          // Master volume multiplier for this tower

    /// <summary>
    /// Fired when the tower becomes fixed.
    /// External systems (Quest/Puzzle manager) can subscribe to update progression.
    /// </summary>
    public System.Action<HarmonicTower> OnTowerFixed;

    /// <summary>
    /// Dedicated AudioSource for this tower (3D configured).
    /// NOTE: in this implementation, most playback is delegated to AudioManager,
    /// but this AudioSource can be used by derived classes if needed.
    /// </summary>
    protected AudioSource towerAudioSource;

    // -----------------------------
    // Unity Lifecycle
    // -----------------------------

    /// <summary>
    /// Initializes audio and performs initial setup.
    /// </summary>
    protected virtual void Start()
    {
        // Initialize an AudioSource on this GameObject for 3D spatial settings / future use.
        InitializeAudioSource();

        // Log the initial tower state for debugging.
        Debug.Log($"🗼 Tower initialized: {gameObject.name} - Fixed: {isFixed}");
    }

    /// <summary>
    /// Adds and configures an AudioSource on the tower GameObject.
    /// This provides consistent 3D audio settings across all towers.
    /// </summary>
    protected virtual void InitializeAudioSource()
    {
        towerAudioSource = gameObject.AddComponent<AudioSource>();
        towerAudioSource.playOnAwake = false;
        towerAudioSource.loop = false;

        // Configure as 3D audio.
        towerAudioSource.spatialBlend = 1.0f;
        towerAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        towerAudioSource.minDistance = 2f;
        towerAudioSource.maxDistance = 25f;

        Debug.Log($"🔊 Tower AudioSource initialized for: {gameObject.name}");
    }

    // -----------------------------
    // Interaction / State Change
    // -----------------------------

    /// <summary>
    /// Called when the player interacts with the tower.
    /// If the tower is already fixed, plays a feedback sound and exits.
    /// Otherwise plays interaction sound and proceeds to fix the tower.
    /// </summary>
    public virtual void Interact()
    {
        // If the tower is already fixed, do not execute the fixing logic again.
        if (isFixed)
        {
            Debug.Log("⚠️ Tower already fixed");

            // Feedback SFX for "already fixed" interaction.
            // NOTE: Uses string fallback, expecting AudioManager to resolve the ID.
            PlayTowerSound("tower_already_fixed", towerVolume * 0.5f);
            return;
        }

        // Play interaction SFX BEFORE fixing.
        // If towerInteractSound is not assigned, fallback to "tower_interact".
        PlayTowerSound(towerInteractSound, "tower_interact", towerVolume * 0.7f);

        // Proceed to fix the tower.
        FixTower();
    }

    /// <summary>
    /// Marks the tower as fixed and triggers:
    /// - Fix SFX
    /// - Activation SFX
    /// - Quest notification event
    /// - Optional ambient/environment SFX after activation
    /// </summary>
    protected virtual void FixTower()
    {
        // Update state first to prevent re-entrancy.
        isFixed = true;

        // Main "fix" sound (clip if assigned, otherwise fallback ID).
        PlayTowerSound(towerFixSound, "tower_fix", towerVolume);

        // Additional "activation" sound (clip if assigned, otherwise fallback ID).
        PlayTowerSound(towerActivationSound, "tower_activation", towerVolume * 0.8f);

        // Notify any listeners (Quest/Puzzle system).
        OnTowerFixed?.Invoke(this);

        Debug.Log($"✅ Tower fixed: {gameObject.name}");

        // Optional ambient SFX after successful activation.
        PlayTowerSound("environment_harmonic", towerVolume * 0.3f);
    }

    // -----------------------------
    // Audio Helpers
    // -----------------------------

    /// <summary>
    /// Centralized method to play a tower sound with fallback logic:
    /// - If a specific AudioClip is provided, play it.
    /// - Otherwise try to play a fallback sound by string ID (AudioManager database).
    /// </summary>
    /// <param name="specificClip">Specific clip assigned in the inspector (can be null).</param>
    /// <param name="fallbackSound">Fallback sound ID to be resolved by AudioManager (can be empty).</param>
    /// <param name="volume">Volume multiplier for this playback.</param>
    protected virtual void PlayTowerSound(AudioClip specificClip, string fallbackSound, float volume = 1.0f)
    {
        if (specificClip != null)
        {
            // Play the explicit clip if available.
            PlayTowerSound(specificClip, volume);
            Debug.Log($"🔊 Playing tower sound: {specificClip.name}");
        }
        else if (!string.IsNullOrEmpty(fallbackSound))
        {
            // Otherwise play a fallback sound via AudioManager (string-based).
            PlayTowerSound(fallbackSound, volume);
            Debug.Log($"🔊 Playing fallback tower sound: {fallbackSound}");
        }
    }

    /// <summary>
    /// Plays an SFX using an AudioClip through AudioManager (if available).
    /// </summary>
    protected void PlayTowerSound(AudioClip clip, float volume = 1.0f)
    {
        // Guard: do nothing if clip or AudioManager are missing.
        if (clip != null && AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX(clip, volume);
        }
    }

    /// <summary>
    /// Plays an SFX by string ID.
    /// This method uses reflection to support different AudioManager signatures:
    /// - PlaySFX(string)
    /// - PlaySFX(AudioClip, float) + database lookup (placeholder)
    /// </summary>
    protected void PlayTowerSound(string soundName, float volume = 1.0f)
    {
        if (AudioManager.instance != null)
        {
            // Try to find a method PlaySFX(string)
            var stringMethod = AudioManager.instance.GetType().GetMethod("PlaySFX", new[] { typeof(string) });
            if (stringMethod != null)
            {
                // NOTE: This invocation currently ignores the 'volume' parameter
                // because the reflected method signature is PlaySFX(string) only.
                // If you add PlaySFX(string, float) in AudioManager, update this.
                stringMethod.Invoke(AudioManager.instance, new object[] { soundName });
            }
            else
            {
                // Fallback: attempt to use PlaySFX(AudioClip, float) if present.
                var clipMethod = AudioManager.instance.GetType().GetMethod("PlaySFX", new[] { typeof(AudioClip), typeof(float) });
                if (clipMethod != null)
                {
                    // Attempt to access a hypothetical SFX database to resolve the clip.
                    // NOTE: database lookup logic is not implemented here.
                    var databaseField = AudioManager.instance.GetType().GetField("sfxDatabase");
                    if (databaseField != null)
                    {
                        Debug.LogWarning($"🔧 Using fallback for sound: {soundName}");
                        // TODO: Implement database lookup for 'soundName' and call clipMethod.
                    }
                }
                else
                {
                    // No compatible method found.
                    Debug.LogError($"❌ No PlaySFX method found in AudioManager for sound: {soundName}");
                }
            }
        }
    }

    /// <summary>
    /// Plays a 3D sound at a specific world position through AudioManager.
    /// Useful for spatial SFX that should not be bound to the tower AudioSource lifecycle.
    /// </summary>
    protected void PlayTowerSound3D(AudioClip clip, Vector3 position, float volume = 1.0f)
    {
        if (clip != null && AudioManager.instance != null)
        {
            AudioManager.instance.PlaySoundEffect3D(clip, position, volume);
        }
    }

    // -----------------------------
    // Error / Progression Audio
    // -----------------------------

    /// <summary>
    /// Plays a dedicated error/state feedback sound.
    /// Intended for derived classes (locked/not ready/failed states).
    /// </summary>
    protected virtual void PlayTowerErrorSound(string errorType = "generic")
    {
        switch (errorType.ToLower())
        {
            case "not_ready":
                PlayTowerSound("tower_not_ready", towerVolume * 0.6f);
                break;

            case "locked":
                PlayTowerSound("tower_locked", towerVolume * 0.7f);
                break;

            case "failed":
                PlayTowerSound("tower_failed", towerVolume * 0.8f);
                break;

            default:
                PlayTowerSound("ui_error", towerVolume * 0.5f);
                break;
        }
    }

    /// <summary>
    /// Plays a progression sound step (1..5) for intermediate puzzle milestones.
    /// </summary>
    protected virtual void PlayTowerProgressSound(int progressStep)
    {
        // Clamp step to avoid invalid IDs.
        string progressSound = $"puzzle_progress_{Mathf.Clamp(progressStep, 1, 5)}";
        PlayTowerSound(progressSound, towerVolume * 0.6f);
        Debug.Log($"🔊 Playing tower progress sound: {progressSound}");
    }

    // -----------------------------
    // External Control
    // -----------------------------

    /// <summary>
    /// Forces the tower to be fixed without requiring player interaction.
    /// Useful for debug, save/load state restoration, or quest scripting.
    /// </summary>
    public virtual void ForceFixTower()
    {
        // Avoid double-fix and duplicate event firing.
        if (isFixed)
        {
            Debug.Log($"⚠️ Tower {gameObject.name} already fixed - skipping");
            return;
        }

        Debug.Log($"🔧 FORCE FIXING TOWER: {gameObject.name}");

        // Set state immediately to prevent re-entrancy/loops.
        isFixed = true;

        // Play activation sounds (same set used by FixTower).
        PlayTowerSound(towerFixSound, "tower_fix", towerVolume);
        PlayTowerSound(towerActivationSound, "tower_activation", towerVolume * 0.8f);

        // Notify quest system.
        OnTowerFixed?.Invoke(this);

        Debug.Log($"✅ Tower force-fixed: {gameObject.name}");
    }

    // -----------------------------
    // Editor / Debug Utilities
    // -----------------------------

    /// <summary>
    /// Editor context menu: tests the full fixing pipeline (if not fixed).
    /// </summary>
    [ContextMenu("Test Fix Tower")]
    public virtual void TestFixTower()
    {
        if (!isFixed)
        {
            Debug.Log("🧪 Testing tower fix...");

            // Debug test sound to confirm audio pipeline is working.
            PlayTowerSound("debug_test", towerVolume * 0.5f);

            FixTower();
        }
        else
        {
            Debug.Log("⚠️ Tower already fixed - cannot test");
        }
    }

    /// <summary>
    /// Editor context menu: tests interaction logic (including already-fixed case).
    /// </summary>
    [ContextMenu("Test Tower Interaction")]
    public virtual void TestTowerInteraction()
    {
        Debug.Log("🧪 Testing tower interaction...");
        Interact();
    }

    /// <summary>
    /// Editor context menu: plays only the "fix" sound (clip or fallback).
    /// </summary>
    [ContextMenu("Test Fix Sound")]
    public void TestFixSound()
    {
        if (towerFixSound != null)
        {
            PlayTowerSound(towerFixSound, towerVolume);
        }
        else
        {
            PlayTowerSound("tower_fix", towerVolume);
        }
    }

    /// <summary>
    /// Editor context menu: plays only the "activation" sound (clip or fallback).
    /// </summary>
    [ContextMenu("Test Activation Sound")]
    public void TestActivationSound()
    {
        if (towerActivationSound != null)
        {
            PlayTowerSound(towerActivationSound, towerVolume);
        }
        else
        {
            PlayTowerSound("tower_activation", towerVolume);
        }
    }

    /// <summary>
    /// Resets the tower state to "not fixed".
    /// Intended for debug or puzzle reset logic.
    /// </summary>
    [ContextMenu("Reset Tower")]
    public virtual void ResetTower()
    {
        bool wasFixed = isFixed;
        isFixed = false;

        // Only play reset feedback if we actually changed from fixed -> not fixed.
        if (wasFixed)
        {
            PlayTowerSound("tower_reset", towerVolume * 0.7f);
            Debug.Log($"🔄 Tower reset: {gameObject.name}");
        }
    }

    // -----------------------------
    // Cleanup
    // -----------------------------

    /// <summary>
    /// Ensures audio is stopped and references are cleaned on destruction.
    /// </summary>
    protected virtual void OnDestroy()
    {
        // Stop any playing sound on the tower AudioSource.
        if (towerAudioSource != null && towerAudioSource.isPlaying)
        {
            towerAudioSource.Stop();
        }

        Debug.Log($"🔇 Tower audio cleaned up: {gameObject.name}");
    }

    // -----------------------------
    // Protected Accessors
    // -----------------------------

    /// <summary>
    /// Allows derived classes to access the configured AudioSource.
    /// </summary>
    protected AudioSource GetTowerAudioSource()
    {
        return towerAudioSource;
    }
}
