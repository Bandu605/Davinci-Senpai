// -----------------------------------------------------------------------------------------
// File: Script/Audio/PlayerAudioSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Centralized audio system for player character movement, interactions, and environmental sounds.
/// Integrates with MovementSystem, InteractionSystem, and AudioManager for comprehensive audio control.
/// Features safety mechanisms, dynamic audio clip loading, and detailed debugging capabilities.
/// </summary>
/// <remarks>
/// This system manages all player-related audio through AudioManager integration.
/// Provides event-driven audio playback, pitch safety checks, and emergency audio fixes.
/// Supports both ScriptableObject-based and manual audio clip assignment.
/// </remarks>
public class PlayerAudioSystem : MonoBehaviour
{
    [Header("Audio Clips Configuration")]
    [Tooltip("MovementAudioClips ScriptableObject containing all player audio clips.")]
    [SerializeField] private MovementAudioClips movementClips;

    [Header("Footstep Timing Settings")]
    [Tooltip("Time interval between walk footsteps in seconds.")]
    [SerializeField] private float walkStepInterval = 0.5f;

    [Tooltip("Time interval between run footsteps in seconds.")]
    [SerializeField] private float runStepInterval = 0.3f;

    [Tooltip("Time interval between crouch footsteps in seconds.")]
    [SerializeField] private float crouchStepInterval = 0.7f;

    [Tooltip("Volume multiplier for footstep sounds.")]
    [SerializeField] private float footstepVolume = 0.3f;

    [Header("Audio Safety Settings")]
    [Tooltip("Enables automatic audio safety checks and corrections.")]
    [SerializeField] private bool enableAudioSafety = true;

    [Tooltip("Interval in seconds between pitch safety checks.")]
    [SerializeField] private float pitchCheckInterval = 3f;

    [Header("Manual Clip Assignment (Fallback)")]
    [Tooltip("Manual assignment of walk footstep audio clips.")]
    [SerializeField] private List<AudioClip> manualWalkFootsteps = new List<AudioClip>();

    [Tooltip("Manual assignment of run footstep audio clips.")]
    [SerializeField] private List<AudioClip> manualRunFootsteps = new List<AudioClip>();

    [Tooltip("Manual assignment of crouch footstep audio clips.")]
    [SerializeField] private List<AudioClip> manualCrouchFootsteps = new List<AudioClip>();

    [Tooltip("Manual assignment of jump audio clip.")]
    [SerializeField] private AudioClip manualJump;

    [Tooltip("Manual assignment of landing audio clip.")]
    [SerializeField] private AudioClip manualLand;

    [Tooltip("Manual assignment of start running audio clip.")]
    [SerializeField] private AudioClip manualStartRunning;

    [Tooltip("Manual assignment of stop running audio clip.")]
    [SerializeField] private AudioClip manualStopRunning;

    [Tooltip("Manual assignment of start crouching audio clip.")]
    [SerializeField] private AudioClip manualStartCrouching;

    [Tooltip("Manual assignment of stop crouching audio clip.")]
    [SerializeField] private AudioClip manualStopCrouching;

    [Tooltip("Manual assignment of pickup audio clip.")]
    [SerializeField] private AudioClip manualPickup;

    [Tooltip("Manual assignment of interaction audio clip.")]
    [SerializeField] private AudioClip manualInteract;

    [Header("Debug Settings")]
    [Tooltip("Enables detailed debug logging for audio system operations.")]
    [SerializeField] private bool enableDebugLogs = true;

    /// <summary>
    /// Reference to MovementSystem component for movement state tracking.
    /// </summary>
    private MovementSystem movementSystem;

    /// <summary>
    /// Reference to InteractionSystem component for interaction event handling.
    /// </summary>
    private InteractionSystem interactionSystem;

    /// <summary>
    /// Timer for footstep interval tracking.
    /// </summary>
    private float stepTimer = 0f;

    /// <summary>
    /// Current array of footstep audio clips based on movement state.
    /// </summary>
    private AudioClip[] currentFootsteps;

    /// <summary>
    /// Current step interval based on movement state.
    /// </summary>
    private float currentStepInterval;

    /// <summary>
    /// Previous grounded state for landing detection.
    /// </summary>
    private bool wasGrounded = true;

    /// <summary>
    /// Previous running state for state change detection.
    /// </summary>
    private bool wasRunning = false;

    /// <summary>
    /// Previous crouching state for state change detection.
    /// </summary>
    private bool wasCrouching = false;

    /// <summary>
    /// Previous jumping state for jump detection.
    /// </summary>
    private bool wasJumping = false;

    /// <summary>
    /// Flag indicating if player is currently picking up an item (audio lock).
    /// </summary>
    private bool isPickingUpItem = false;

    /// <summary>
    /// Last time pitch safety check was performed.
    /// </summary>
    private float lastPitchCheckTime = 0f;

    /// <summary>
    /// Singleton instance of PlayerAudioSystem for global access.
    /// </summary>
    public static PlayerAudioSystem Instance { get; private set; }

    /// <summary>
    /// Initializes singleton instance and prevents duplicate instances.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Initializes audio system components, dependencies, and event subscriptions.
    /// </summary>
    private void Start()
    {
        FindDependencies();
        SubscribeToEvents();
        InitializeAudioClips();
        RegisterClipsWithAudioManager();

        if (enableDebugLogs) Debug.Log("✅ PlayerAudioSystem completamente inizializzato");
    }

    /// <summary>
    /// Finds and caches references to required system dependencies.
    /// </summary>
    /// <remarks>
    /// Searches for MovementSystem and InteractionSystem components on current GameObject or in scene.
    /// Logs errors if critical dependencies are missing.
    /// </remarks>
    private void FindDependencies()
    {
        movementSystem = GetComponent<MovementSystem>();
        if (movementSystem == null)
        {
            movementSystem = FindObjectOfType<MovementSystem>();
            if (movementSystem == null)
                Debug.LogError("❌ MovementSystem non trovato! Assicurati che esista nella scena.");
        }

        interactionSystem = GetComponent<InteractionSystem>();
        if (interactionSystem == null)
        {
            interactionSystem = FindObjectOfType<InteractionSystem>();
        }
    }

    /// <summary>
    /// Subscribes to InteractionSystem events for audio playback.
    /// </summary>
    /// <remarks>
    /// Listens for pickup and interaction events to play corresponding audio.
    /// Provides fallback if InteractionSystem is not available.
    /// </remarks>
    private void SubscribeToEvents()
    {
        if (interactionSystem != null)
        {
            interactionSystem.OnPickup += OnPickup;
            interactionSystem.OnInteract += OnInteract;
            if (enableDebugLogs) Debug.Log("✅ Sottoscritto agli eventi InteractionSystem");
        }
        else
        {
            Debug.LogWarning("⚠️ InteractionSystem non trovato - eventi audio interaction non disponibili");
        }
    }

    /// <summary>
    /// Registers all audio clips with AudioManager for centralized playback.
    /// </summary>
    /// <remarks>
    /// Registers footstep arrays and single audio clips with unique names.
    /// Each clip is added to AudioManager's SFX database for consistent playback.
    /// </remarks>
    private void RegisterClipsWithAudioManager()
    {
        if (AudioManager.instance == null)
        {
            Debug.LogError("❌ AudioManager non trovato nella scena!");
            return;
        }

        if (movementClips != null)
        {
            // Register footstep arrays
            if (movementClips.walkFootsteps != null)
            {
                foreach (var clip in movementClips.walkFootsteps)
                {
                    if (clip != null)
                        AudioManager.instance.AddSFXToDatabase($"Walk_{clip.name}", clip, footstepVolume);
                }
            }

            if (movementClips.runFootsteps != null)
            {
                foreach (var clip in movementClips.runFootsteps)
                {
                    if (clip != null)
                        AudioManager.instance.AddSFXToDatabase($"Run_{clip.name}", clip, footstepVolume);
                }
            }

            if (movementClips.crouchFootsteps != null)
            {
                foreach (var clip in movementClips.crouchFootsteps)
                {
                    if (clip != null)
                        AudioManager.instance.AddSFXToDatabase($"Crouch_{clip.name}", clip, footstepVolume);
                }
            }

            // Register single audio clips
            RegisterSingleClip(movementClips.jump, "Jump", 0.5f);
            RegisterSingleClip(movementClips.land, "Land", 0.5f);
            RegisterSingleClip(movementClips.startRunning, "StartRunning", 0.4f);
            RegisterSingleClip(movementClips.stopRunning, "StopRunning", 0.4f);
            RegisterSingleClip(movementClips.startCrouching, "StartCrouching", 0.4f);
            RegisterSingleClip(movementClips.stopCrouching, "StopCrouching", 0.4f);
            RegisterSingleClip(movementClips.pickup, "Pickup", 0.6f);
            RegisterSingleClip(movementClips.interact, "Interact", 0.6f);
        }

        if (enableDebugLogs) Debug.Log("✅ Tutti i clip registrati con AudioManager");
    }

    /// <summary>
    /// Helper method to register a single audio clip with AudioManager.
    /// </summary>
    /// <param name="clip">Audio clip to register.</param>
    /// <param name="name">Unique name identifier for the clip.</param>
    /// <param name="volume">Volume level for the clip.</param>
    private void RegisterSingleClip(AudioClip clip, string name, float volume)
    {
        if (clip != null && AudioManager.instance != null)
        {
            AudioManager.instance.AddSFXToDatabase(name, clip, volume);
        }
    }

    /// <summary>
    /// Initializes audio clips from ScriptableObject or creates from manual assignments.
    /// </summary>
    /// <remarks>
    /// Primary source is MovementAudioClips ScriptableObject.
    /// Fallback to manual assignments if ScriptableObject is not provided.
    /// </remarks>
    private void InitializeAudioClips()
    {
        if (movementClips == null)
        {
            CreateClipsFromManualAssignments();
        }

        if (movementClips != null)
        {
            UpdateDebugInfo();
            if (enableDebugLogs) Debug.Log($"✅ Audio clips caricati: {GetTotalClips()} clip totali");
        }
        else
        {
            Debug.LogError("❌ Nessun audio clip disponibile! Assegna i file audio nell'Inspector.");
        }
    }

    /// <summary>
    /// Creates MovementAudioClips asset from manually assigned audio clips.
    /// </summary>
    /// <remarks>
    /// Used as fallback when MovementAudioClips ScriptableObject is not provided.
    /// Converts manual clip assignments into a ScriptableObject for consistent handling.
    /// </remarks>
    private void CreateClipsFromManualAssignments()
    {
        movementClips = ScriptableObject.CreateInstance<MovementAudioClips>();

        if (manualWalkFootsteps.Count > 0)
        {
            movementClips.walkFootsteps = manualWalkFootsteps.ToArray();
        }

        if (manualRunFootsteps.Count > 0)
        {
            movementClips.runFootsteps = manualRunFootsteps.ToArray();
        }

        if (manualCrouchFootsteps.Count > 0)
        {
            movementClips.crouchFootsteps = manualCrouchFootsteps.ToArray();
        }

        movementClips.jump = manualJump;
        movementClips.land = manualLand;
        movementClips.startRunning = manualStartRunning;
        movementClips.stopRunning = manualStopRunning;
        movementClips.startCrouching = manualStartCrouching;
        movementClips.stopCrouching = manualStopCrouching;
        movementClips.pickup = manualPickup;
        movementClips.interact = manualInteract;

        UpdateDebugInfo();
        Debug.Log("✅ Clip audio creati da assegnamenti manuali");
    }

    /// <summary>
    /// Main update loop handling audio playback and safety checks.
    /// </summary>
    /// <remarks>
    /// Processes footstep timing, landing detection, state changes, and audio safety.
    /// Uses unscaled delta time for consistent timing regardless of time scale.
    /// </remarks>
    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        CheckAudioSafety();

        if (movementSystem == null) return;

        if (!isPickingUpItem)
        {
            if (!movementSystem.IsExternallyLocked)
            {
                HandleFootsteps(deltaTime);
                HandleLanding();
                HandleStateChanges();
            }
            HandleJump();
        }
    }

    /// <summary>
    /// Performs periodic audio safety checks.
    /// </summary>
    /// <remarks>
    /// Checks for time scale issues and AudioListener pause state.
    /// Runs at configured intervals when audio safety is enabled.
    /// </remarks>
    private void CheckAudioSafety()
    {
        if (!enableAudioSafety) return;

        if (Time.unscaledTime - lastPitchCheckTime >= pitchCheckInterval)
        {
            CheckForTimeScaleIssues();
            lastPitchCheckTime = Time.unscaledTime;
        }
    }

    /// <summary>
    /// Checks for problematic time scale values affecting audio playback.
    /// </summary>
    /// <remarks>
    /// Warns about extreme time scale values and fixes AudioListener pause state.
    /// Critical for maintaining proper audio pitch and timing.
    /// </remarks>
    private void CheckForTimeScaleIssues()
    {
        if (Time.timeScale < 0.1f || Time.timeScale > 2.0f)
        {
            Debug.LogWarning($"⚠️ TimeScale out of safe range: {Time.timeScale}");
        }

        if (AudioListener.pause)
        {
            Debug.LogError("❌ AudioListener is PAUSED!");
            AudioListener.pause = false;
        }
    }

    /// <summary>
    /// Handles footstep audio playback based on movement state.
    /// </summary>
    /// <param name="deltaTime">Unscaled delta time for consistent timing.</param>
    /// <remarks>
    /// Manages footstep timing intervals for walk, run, and crouch states.
    /// Selects appropriate footstep clips based on current movement state.
    /// </remarks>
    private void HandleFootsteps(float deltaTime)
    {
        if (movementSystem.IsExternallyLocked)
        {
            stepTimer = 0f;
            return;
        }

        if (!movementSystem.IsGrounded || !movementSystem.IsMoving)
        {
            stepTimer = 0f;
            return;
        }

        AudioClip[] newFootsteps = null;
        float newStepInterval = walkStepInterval;
        string footstepType = "Walk";

        if (movementSystem.IsCrouching)
        {
            newFootsteps = movementClips?.crouchFootsteps;
            newStepInterval = crouchStepInterval;
            footstepType = "Crouch";
        }
        else if (movementSystem.IsRunning)
        {
            newFootsteps = movementClips?.runFootsteps;
            newStepInterval = runStepInterval;
            footstepType = "Run";
        }
        else
        {
            newFootsteps = movementClips?.walkFootsteps;
            newStepInterval = walkStepInterval;
            footstepType = "Walk";
        }

        if (newFootsteps != currentFootsteps || newStepInterval != currentStepInterval)
        {
            currentFootsteps = newFootsteps;
            currentStepInterval = newStepInterval;
        }

        if (currentFootsteps == null || currentFootsteps.Length == 0)
        {
            return;
        }

        stepTimer += deltaTime;

        if (stepTimer >= currentStepInterval)
        {
            PlayRandomFootstep(footstepType);
            stepTimer = 0f;
        }
    }

    /// <summary>
    /// Plays a random footstep sound from the current footstep array via AudioManager.
    /// </summary>
    /// <param name="footstepType">Type of footstep (Walk, Run, Crouch) for naming.</param>
    /// <remarks>
    /// Selects random clip from current footstep array and plays through AudioManager.
    /// Uses consistent naming convention for AudioManager sound lookup.
    /// </remarks>
    private void PlayRandomFootstep(string footstepType)
    {
        if (currentFootsteps == null || currentFootsteps.Length == 0) return;
        if (AudioManager.instance == null) return;

        int randomIndex = Random.Range(0, currentFootsteps.Length);
        AudioClip clip = currentFootsteps[randomIndex];

        if (clip != null)
        {
            string soundName = $"{footstepType}_{clip.name}";
            AudioManager.instance.PlaySFX(soundName);

            if (enableDebugLogs) Debug.Log($"🔊 Footstep played via AudioManager: {soundName}");
        }
    }

    /// <summary>
    /// Detects and handles landing from jumps or falls.
    /// </summary>
    /// <remarks>
    /// Compares current and previous grounded states to detect landing events.
    /// Plays landing sound when player touches ground after being airborne.
    /// </remarks>
    private void HandleLanding()
    {
        bool isGrounded = movementSystem.IsGrounded;
        if (!wasGrounded && isGrounded && movementSystem.Velocity.y < 0)
        {
            PlayLandSound();
        }
        wasGrounded = isGrounded;
    }

    /// <summary>
    /// Detects and handles jump initiation.
    /// </summary>
    /// <remarks>
    /// Compares current and previous jumping states to detect jump start.
    /// Plays jump sound when player initiates jump.
    /// </remarks>
    private void HandleJump()
    {
        if (movementSystem.IsExternallyLocked)
        {
            wasJumping = movementSystem.IsJumping;
            return;
        }

        if (movementSystem.IsJumping && !wasJumping)
        {
            PlayJumpSound();
        }
        wasJumping = movementSystem.IsJumping;
    }

    /// <summary>
    /// Detects and handles movement state changes (running/crouching).
    /// </summary>
    /// <remarks>
    /// Monitors running and crouching state changes for transition sounds.
    /// Plays appropriate start/stop sounds for state transitions.
    /// </remarks>
    private void HandleStateChanges()
    {
        if (movementSystem.IsRunning && !wasRunning)
        {
            PlayStartRunningSound();
        }
        else if (!movementSystem.IsRunning && wasRunning)
        {
            PlayStopRunningSound();
        }

        if (movementSystem.IsCrouching && !wasCrouching)
        {
            PlayStartCrouchingSound();
        }
        else if (!movementSystem.IsCrouching && wasCrouching)
        {
            PlayStopCrouchingSound();
        }

        wasRunning = movementSystem.IsRunning;
        wasCrouching = movementSystem.IsCrouching;
    }

    /// <summary>
    /// Plays jump sound via AudioManager.
    /// </summary>
    /// <remarks>
    /// Uses AudioManager's SFX system for consistent audio playback.
    /// </remarks>
    public void PlayJumpSound()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX("Jump");
            if (enableDebugLogs) Debug.Log("🔊 Suono salto riprodotto via AudioManager");
        }
    }

    /// <summary>
    /// Plays landing sound via AudioManager.
    /// </summary>
    /// <remarks>
    /// Uses AudioManager's SFX system for consistent audio playback.
    /// </remarks>
    public void PlayLandSound()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX("Land");
            if (enableDebugLogs) Debug.Log("🔊 Suono atterraggio riprodotto via AudioManager");
        }
    }

    /// <summary>
    /// Plays start running sound via AudioManager.
    /// </summary>
    /// <remarks>
    /// Uses AudioManager's SFX system for consistent audio playback.
    /// </remarks>
    public void PlayStartRunningSound()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX("StartRunning");
            if (enableDebugLogs) Debug.Log("🔊 Suono inizio corsa riprodotto via AudioManager");
        }
    }

    /// <summary>
    /// Plays stop running sound via AudioManager.
    /// </summary>
    /// <remarks>
    /// Uses AudioManager's SFX system for consistent audio playback.
    /// </remarks>
    public void PlayStopRunningSound()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX("StopRunning");
            if (enableDebugLogs) Debug.Log("🔊 Suono fine corsa riprodotto via AudioManager");
        }
    }

    /// <summary>
    /// Plays start crouching sound via AudioManager.
    /// </summary>
    /// <remarks>
    /// Uses AudioManager's SFX system for consistent audio playback.
    /// </remarks>
    public void PlayStartCrouchingSound()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX("StartCrouching");
            if (enableDebugLogs) Debug.Log("🔊 Suono inizio accovacciamento riprodotto via AudioManager");
        }
    }

    /// <summary>
    /// Plays stop crouching sound via AudioManager.
    /// </summary>
    /// <remarks>
    /// Uses AudioManager's SFX system for consistent audio playback.
    /// </remarks>
    public void PlayStopCrouchingSound()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX("StopCrouching");
            if (enableDebugLogs) Debug.Log("🔊 Suono fine accovacciamento riprodotto via AudioManager");
        }
    }

    /// <summary>
    /// Event handler for pickup interactions.
    /// </summary>
    /// <remarks>
    /// Sets audio lock to prevent conflicting audio during pickup.
    /// Plays pickup sound via AudioManager.
    /// </remarks>
    private void OnPickup()
    {
        isPickingUpItem = true;

        if (enableDebugLogs) Debug.Log("🔒 Audio bloccato per pickup");

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX("Pickup");
            if (enableDebugLogs) Debug.Log("🔊 Suono pickup riprodotto via AudioManager");
        }
    }

    /// <summary>
    /// Event handler for interaction events.
    /// </summary>
    /// <remarks>
    /// Plays interaction sound via AudioManager.
    /// </remarks>
    private void OnInteract()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX("Interact");
            if (enableDebugLogs) Debug.Log("🔊 Suono interazione riprodotto via AudioManager");
        }
    }

    /// <summary>
    /// Sets footstep volume level.
    /// </summary>
    /// <param name="volume">Volume level between 0.0 and 1.0.</param>
    /// <remarks>
    /// Updates footstep volume for future footstep playback.
    /// Volume is clamped to valid range [0, 1].
    /// </remarks>
    public void SetFootstepsVolume(float volume)
    {
        footstepVolume = Mathf.Clamp01(volume);
    }

    /// <summary>
    /// Note: Action volume is now managed by AudioManager.
    /// </summary>
    public void SetActionsVolume(float volume)
    {
        // Volume is now managed by AudioManager
    }

    /// <summary>
    /// Note: Voice volume is now managed by AudioManager.
    /// </summary>
    public void SetVoiceVolume(float volume)
    {
        // Volume is now managed by AudioManager
    }

    /// <summary>
    /// Immediately unlocks audio system from pickup lock.
    /// </summary>
    /// <remarks>
    /// Forces immediate release of audio lock for emergency situations.
    /// Used when pickup animations or interactions are interrupted.
    /// </remarks>
    public void ForceUnlockAudioImmediate()
    {
        if (isPickingUpItem)
        {
            isPickingUpItem = false;
            if (enableDebugLogs) Debug.Log("🔓 Audio forzatamente sbloccato IMMEDIATAMENTE (Pickup Lock)");
        }
        else
        {
            if (enableDebugLogs) Debug.Log("🔓 Audio già sbloccato - nessuna azione necessaria");
        }
    }

    /// <summary>
    /// Alias for ForceUnlockAudioImmediate for backward compatibility.
    /// </summary>
    public void ForceUnlockAudio()
    {
        ForceUnlockAudioImmediate();
    }

    /// <summary>
    /// ContextMenu method for emergency audio system fixes.
    /// </summary>
    /// <remarks>
    /// Performs comprehensive audio system reset:
    /// - Normalizes time scale to 1.0
    /// - Unpauses AudioListener
    /// - Calls AudioManager's issue fixing methods
    /// </remarks>
    [ContextMenu("Emergency Audio Fix")]
    public void EmergencyAudioFix()
    {
        Time.timeScale = 1.0f;
        AudioListener.pause = false;

        if (AudioManager.instance != null)
        {
            // USE THE CORRECT METHOD
            AudioManager.instance.TryFixCommonIssues();
        }

        Debug.Log($"🔧 EMERGENCY AUDIO FIX: TimeScale: {Time.timeScale}");
    }

    /// <summary>
    /// ContextMenu method to check audio safety status.
    /// </summary>
    /// <remarks>
    /// Logs current audio safety metrics including time scale and AudioListener state.
    /// Useful for debugging audio issues in editor.
    /// </remarks>
    [ContextMenu("Check Audio Safety")]
    public void CheckAudioSafetyStatus()
    {
        Debug.Log("=== 🔊 AUDIO SAFETY STATUS ===");
        Debug.Log($"Time.timeScale: {Time.timeScale}");
        Debug.Log($"Time.unscaledTime: {Time.unscaledTime}");
        Debug.Log($"AudioListener.pause: {AudioListener.pause}");
        Debug.Log($"Audio Safety Enabled: {enableAudioSafety}");
        Debug.Log($"AudioManager Present: {AudioManager.instance != null}");
    }

    /// <summary>
    /// Programmatically sets MovementAudioClips asset.
    /// </summary>
    /// <param name="clips">MovementAudioClips ScriptableObject to use.</param>
    /// <remarks>
    /// Replaces current audio clips and re-registers with AudioManager.
    /// Useful for dynamic audio theme switching or level-specific sounds.
    /// </remarks>
    public void SetAudioClips(MovementAudioClips clips)
    {
        movementClips = clips;
        if (movementClips != null)
        {
            UpdateDebugInfo();
            RegisterClipsWithAudioManager();
            if (enableDebugLogs) Debug.Log("✅ MovementAudioClips assegnati programmaticamente");
        }
    }

    /// <summary>
    /// Loads walk footstep audio clips programmatically.
    /// </summary>
    /// <param name="clips">Array of AudioClip objects for walk footsteps.</param>
    /// <remarks>
    /// Creates default MovementAudioClips asset if none exists.
    /// Updates debug information after loading.
    /// </remarks>
    public void LoadWalkFootsteps(AudioClip[] clips)
    {
        if (movementClips == null) CreateDefaultClipsAsset();
        movementClips.walkFootsteps = clips;
        if (enableDebugLogs) Debug.Log($"✅ Caricati {clips.Length} walk footsteps");
    }

    /// <summary>
    /// Loads run footstep audio clips programmatically.
    /// </summary>
    /// <param name="clips">Array of AudioClip objects for run footsteps.</param>
    /// <remarks>
    /// Creates default MovementAudioClips asset if none exists.
    /// Updates debug information after loading.
    /// </remarks>
    public void LoadRunFootsteps(AudioClip[] clips)
    {
        if (movementClips == null) CreateDefaultClipsAsset();
        movementClips.runFootsteps = clips;
        if (enableDebugLogs) Debug.Log($"✅ Caricati {clips.Length} run footsteps");
    }

    /// <summary>
    /// Loads crouch footstep audio clips programmatically.
    /// </summary>
    /// <param name="clips">Array of AudioClip objects for crouch footsteps.</param>
    /// <remarks>
    /// Creates default MovementAudioClips asset if none exists.
    /// Updates debug information after loading.
    /// </remarks>
    public void LoadCrouchFootsteps(AudioClip[] clips)
    {
        if (movementClips == null) CreateDefaultClipsAsset();
        movementClips.crouchFootsteps = clips;
        if (enableDebugLogs) Debug.Log($"✅ Caricati {clips.Length} crouch footsteps");
    }

    /// <summary>
    /// Loads jump audio clip programmatically.
    /// </summary>
    /// <param name="clip">AudioClip object for jump sound.</param>
    /// <remarks>
    /// Creates default MovementAudioClips asset if none exists.
    /// Logs confirmation when clip is loaded.
    /// </remarks>
    public void LoadJumpSound(AudioClip clip)
    {
        if (movementClips == null) CreateDefaultClipsAsset();
        movementClips.jump = clip;
        if (enableDebugLogs && clip != null) Debug.Log($"✅ Caricato jump sound: {clip.name}");
    }

    /// <summary>
    /// Loads landing audio clip programmatically.
    /// </summary>
    /// <param name="clip">AudioClip object for landing sound.</param>
    /// <remarks>
    /// Creates default MovementAudioClips asset if none exists.
    /// Logs confirmation when clip is loaded.
    /// </remarks>
    public void LoadLandSound(AudioClip clip)
    {
        if (movementClips == null) CreateDefaultClipsAsset();
        movementClips.land = clip;
        if (enableDebugLogs && clip != null) Debug.Log($"✅ Caricato land sound: {clip.name}");
    }

    /// <summary>
    /// Loads audio clips from Resources folders.
    /// </summary>
    /// <param name="walkPath">Resources path for walk footsteps.</param>
    /// <param name="runPath">Resources path for run footsteps.</param>
    /// <param name="crouchPath">Resources path for crouch footsteps.</param>
    /// <remarks>
    /// Creates default MovementAudioClips asset if none exists.
    /// Uses Resources.LoadAll to load all AudioClips from specified paths.
    /// </remarks>
    public void LoadClipsFromResources(string walkPath, string runPath, string crouchPath)
    {
        if (movementClips == null) CreateDefaultClipsAsset();
        movementClips.walkFootsteps = Resources.LoadAll<AudioClip>(walkPath);
        movementClips.runFootsteps = Resources.LoadAll<AudioClip>(runPath);
        movementClips.crouchFootsteps = Resources.LoadAll<AudioClip>(crouchPath);
        UpdateDebugInfo();
        if (enableDebugLogs) Debug.Log($"✅ Caricati da Resources: {movementClips.walkFootsteps.Length} walk, {movementClips.runFootsteps.Length} run, {movementClips.crouchFootsteps.Length} crouch");
    }

    /// <summary>
    /// Creates a default MovementAudioClips ScriptableObject instance.
    /// </summary>
    /// <remarks>
    /// Used as fallback when no MovementAudioClips asset is assigned.
    /// Ensures system has valid clip container for programmatic assignment.
    /// </remarks>
    private void CreateDefaultClipsAsset()
    {
        movementClips = ScriptableObject.CreateInstance<MovementAudioClips>();
        if (enableDebugLogs) Debug.Log("✅ Creato MovementAudioClips default");
    }

    /// <summary>
    /// Updates debug information about loaded audio clips.
    /// </summary>
    /// <remarks>
    /// Calculates and logs counts of loaded clips for each category.
    /// Useful for verifying audio clip loading in debug mode.
    /// </remarks>
    private void UpdateDebugInfo()
    {
        if (movementClips != null)
        {
            int walkCount = movementClips.walkFootsteps?.Length ?? 0;
            int runCount = movementClips.runFootsteps?.Length ?? 0;
            int crouchCount = movementClips.crouchFootsteps?.Length ?? 0;

            if (enableDebugLogs)
            {
                Debug.Log($"📊 Audio Stats - Walk: {walkCount}, Run: {runCount}, Crouch: {crouchCount}, Total: {walkCount + runCount + crouchCount}");
            }
        }
    }

    /// <summary>
    /// Calculates total number of audio clips loaded.
    /// </summary>
    /// <returns>Total count of footstep audio clips (walk + run + crouch).</returns>
    private int GetTotalClips()
    {
        if (movementClips == null) return 0;
        return (movementClips.walkFootsteps?.Length ?? 0) +
               (movementClips.runFootsteps?.Length ?? 0) +
               (movementClips.crouchFootsteps?.Length ?? 0);
    }

    /// <summary>
    /// Cleans up event subscriptions when GameObject is destroyed.
    /// </summary>
    private void OnDestroy()
    {
        if (interactionSystem != null)
        {
            interactionSystem.OnPickup -= OnPickup;
            interactionSystem.OnInteract -= OnInteract;
        }
    }

    /// <summary>
    /// ContextMenu method for comprehensive audio system debugging.
    /// </summary>
    /// <remarks>
    /// Logs detailed state information about all audio system components.
    /// Useful for diagnosing audio playback issues in editor.
    /// </remarks>
    [ContextMenu("Debug Audio State")]
    public void DebugAudioState()
    {
        Debug.Log("=== 🔊 PLAYER AUDIO SYSTEM DEBUG ===");
        Debug.Log($"MovementSystem: {movementSystem != null}");
        Debug.Log($"InteractionSystem: {interactionSystem != null}");
        Debug.Log($"AudioManager Present: {AudioManager.instance != null}");
        Debug.Log($"Movement Externally Locked: {movementSystem?.IsExternallyLocked ?? false}");
        Debug.Log($"Is Picking Up Item (Audio Lock): {isPickingUpItem}");
        Debug.Log($"Audio Safety: {enableAudioSafety}");
        Debug.Log($"Last Pitch Check: {Time.unscaledTime - lastPitchCheckTime:F1}s ago");

        if (movementClips != null)
        {
            Debug.Log($"Walk Footsteps: {movementClips.walkFootsteps?.Length ?? 0} clips");
            Debug.Log($"Run Footsteps: {movementClips.runFootsteps?.Length ?? 0} clips");
            Debug.Log($"Crouch Footsteps: {movementClips.crouchFootsteps?.Length ?? 0} clips");
            Debug.Log($"Jump Clip: {movementClips.jump != null}");
            Debug.Log($"Land Clip: {movementClips.land != null}");
            Debug.Log($"Total Clips: {GetTotalClips()}");
        }
        else
        {
            Debug.LogError("❌ MovementAudioClips non assegnato!");
        }

        if (movementSystem != null)
        {
            Debug.Log($"IsGrounded: {movementSystem.IsGrounded}");
            Debug.Log($"IsMoving: {movementSystem.IsMoving}");
            Debug.Log($"IsRunning: {movementSystem.IsRunning}");
            Debug.Log($"IsCrouching: {movementSystem.IsCrouching}");
            Debug.Log($"IsExternallyLocked: {movementSystem.IsExternallyLocked}");
        }
    }

    /// <summary>
    /// ContextMenu method for testing audio playback.
    /// </summary>
    /// <remarks>
    /// Plays test jump sound via AudioManager to verify audio system functionality.
    /// Useful for quick audio system verification in editor.
    /// </remarks>
    [ContextMenu("Test Audio System")]
    public void TestAudioSystem()
    {
        Debug.Log("🔊 Test Audio System via AudioManager");

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX("Jump");
            Debug.Log("🔊 Test jump sound played via AudioManager");
        }
    }
}