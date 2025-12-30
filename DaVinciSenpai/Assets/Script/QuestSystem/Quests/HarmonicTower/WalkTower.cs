// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/WalkTower.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Specialized HarmonicTower that controls one or more moving platforms.
/// Responsibilities:
/// - Configures moving platforms (collider, rigidbody, audio source)
/// - Moves platforms back and forth between start and target positions
/// - Detects when the player is on a platform and applies platform motion to the player
/// - Integrates with an activation lever to trigger tower fixing
/// - Plays platform/player-related SFX (start/stop/move/step on/off, etc.)
/// </summary>
public class WalkTower : HarmonicTower
{
    // -----------------------------
    // Platform Configuration
    // -----------------------------

    [Header("Moving Platforms")]
    [SerializeField] private List<MovingPlatform> movingPlatforms = new List<MovingPlatform>();

    // -----------------------------
    // External References
    // -----------------------------

    [Header("References")]
    [SerializeField] private LeverInteractable activationLever;  // Lever used to activate/fix this tower
    [SerializeField] private GameObject[] activationFlames;      // Visual feedback objects enabled on activation

    // -----------------------------
    // Platform Audio Settings
    // -----------------------------

    [Header("Audio Settings")]
    [SerializeField] private AudioClip platformMoveSound;     // Looping sound while the platform is moving
    [SerializeField] private AudioClip platformStartSound;    // One-shot when a platform starts moving
    [SerializeField] private AudioClip platformStopSound;     // One-shot when a platform stops moving
    [SerializeField] private AudioClip playerStepOnSound;     // One-shot when player steps onto a platform
    [SerializeField] private AudioClip playerStepOffSound;    // One-shot when player steps off a platform
    [SerializeField] private float platformVolume = 0.7f;     // Master volume multiplier for platform-related SFX

    // -----------------------------
    // Player Tracking
    // -----------------------------

    private Transform playerTransform;                  // Cached player transform (from CharacterController)
    private CharacterController playerController;       // Used for height / ground checks approximation
    private MovementSystem playerMovement;              // Custom movement system used to apply platform velocity
    private bool playerFound = false;                   // Prevents platform logic until player is resolved

    // Per-platform AudioSource registry for looping movement sound.
    private Dictionary<MovingPlatform, AudioSource> platformAudioSources = new Dictionary<MovingPlatform, AudioSource>();

    /// <summary>
    /// Serializable platform definition used by the inspector.
    /// Contains both design-time config and runtime cached fields.
    /// </summary>
    [System.Serializable]
    public class MovingPlatform
    {
        // ---- Design-time configuration ----
        public GameObject platformObject;                  // Platform GameObject to move
        public Vector3 moveDirection = Vector3.right;       // Movement direction in world space
        public float moveDistance = 5f;                     // Distance travelled from start to target
        public float moveSpeed = 2f;                        // Movement speed (units/sec)
        public bool isMoving = true;                        // Toggle movement on/off

        // ---- Runtime cached state ----
        [HideInInspector] public Vector3 startPosition;     // Initial position at setup
        [HideInInspector] public Vector3 targetPosition;    // startPosition + direction * distance
        [HideInInspector] public bool movingToTarget = true;// Current movement leg direction
        [HideInInspector] public Vector3 lastPosition;      // Last frame position (debug / movement delta)
        [HideInInspector] public bool playerIsOn = false;   // Whether player is detected on this platform
        [HideInInspector] public Collider platformCollider; // Collider reference (ensures exists)
        [HideInInspector] public bool wasMoving = false;    // Used to detect start/stop transitions
        [HideInInspector] public bool wasPlayerOn = false;  // Used to detect step on/off transitions
    }

    // -----------------------------
    // Unity Lifecycle
    // -----------------------------

    /// <summary>
    /// Initializes the base tower setup, then configures WalkTower-specific behavior.
    /// </summary>
    protected override void Start()
    {
        base.Start();
        InitializeWalkTower();
    }

    /// <summary>
    /// WalkTower initialization:
    /// - Setup each platform (positions, physics components, AudioSource)
    /// - Subscribe to lever events (if configured)
    /// - Disable flames at start (until fixed)
    /// - Locate the player references
    /// </summary>
    private void InitializeWalkTower()
    {
        // Configure each platform (physics + audio + cached positions).
        foreach (var platform in movingPlatforms)
        {
            if (platform.platformObject != null)
                SetupPlatform(platform);
        }

        // Subscribe to lever events to allow lever-driven tower fixing.
        if (activationLever != null)
            activationLever.OnLeverStateChanged += OnLeverStateChanged;

        // Visual feedback starts disabled.
        SetFlamesActive(false);

        // Attempt to resolve player references.
        FindPlayer();

        Debug.Log($"🚶 WalkTower initialized with {movingPlatforms.Count} platforms");
    }

    /// <summary>
    /// Ensures a platform has:
    /// - start/target positions cached
    /// - Collider (non-trigger) for grounded/raycast detection
    /// - Kinematic Rigidbody for stable physics interaction
    /// - A looping 3D AudioSource for movement loop
    /// </summary>
    private void SetupPlatform(MovingPlatform platform)
    {
        // Cache start/target positions used by movement logic.
        platform.startPosition = platform.platformObject.transform.position;
        platform.lastPosition = platform.startPosition;
        platform.targetPosition = platform.startPosition + platform.moveDirection.normalized * platform.moveDistance;

        // Cache collider reference (ensure it exists).
        platform.platformCollider = platform.platformObject.GetComponent<Collider>();
        platform.wasMoving = platform.isMoving;

        // Ensure platform has a collider (required for grounded/raycast detection).
        if (platform.platformCollider == null)
        {
            platform.platformCollider = platform.platformObject.AddComponent<BoxCollider>();
        }
        platform.platformCollider.isTrigger = false;

        // Ensure platform has a kinematic Rigidbody to behave correctly with physics/movement.
        Rigidbody rb = platform.platformObject.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = platform.platformObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;

        // Create a dedicated 3D looping AudioSource for the platform movement loop.
        AudioSource platformAudio = platform.platformObject.AddComponent<AudioSource>();
        platformAudio.playOnAwake = false;
        platformAudio.loop = true;
        platformAudio.spatialBlend = 1.0f; // 3D audio
        platformAudio.rolloffMode = AudioRolloffMode.Logarithmic;
        platformAudio.minDistance = 2f;
        platformAudio.maxDistance = 15f;

        platformAudioSources[platform] = platformAudio;

        Debug.Log($"🏗️ Piattaforma configurata: {platform.platformObject.name}");
    }

    /// <summary>
    /// Attempts to find the player using the "Player" tag and caches:
    /// - CharacterController (for size/feet ray origin)
    /// - MovementSystem (to apply platform velocity)
    /// </summary>
    private void FindPlayer()
    {
        Debug.Log("🔍 Cercando player...");

        GameObject playerWithTag = GameObject.FindGameObjectWithTag("Player");
        if (playerWithTag != null)
        {
            // Resolve components in parent chain (supports nested player hierarchy).
            playerController = playerWithTag.GetComponentInParent<CharacterController>();
            playerMovement = playerWithTag.GetComponentInParent<MovementSystem>();

            if (playerController != null && playerMovement != null)
            {
                playerTransform = playerController.transform;
                playerFound = true;
                Debug.Log($"✅ Player trovato: {playerTransform.name}");
            }
            else
            {
                Debug.LogError("❌ CharacterController o MovementSystem non trovato nel player!");
            }
        }
        else
        {
            Debug.LogError("❌ Nessun GameObject con tag 'Player' trovato!");
        }
    }

    /// <summary>
    /// Main update loop:
    /// - If player not found, periodically re-attempt to resolve it
    /// - Updates platform movement and platform audio status
    /// </summary>
    private void Update()
    {
        // If player is not resolved yet, retry every ~120 frames to avoid heavy calls each frame.
        if (!playerFound)
        {
            if (Time.frameCount % 120 == 0) FindPlayer();
            return;
        }

        UpdateMovingPlatforms();
        UpdatePlatformAudio();
    }

    // -----------------------------
    // Platform Movement
    // -----------------------------

    /// <summary>
    /// Moves active platforms back and forth between start and target positions.
    /// Also:
    /// - Detects player stepping on/off platforms
    /// - Moves the player with the platform (via MovementSystem velocity)
    /// - Plays direction-change SFX when reaching endpoints
    /// </summary>
    private void UpdateMovingPlatforms()
    {
        foreach (var platform in movingPlatforms)
        {
            // Skip invalid or disabled platforms.
            if (!platform.isMoving || platform.platformObject == null)
                continue;

            // Store previous position for delta calculation.
            Vector3 oldPos = platform.platformObject.transform.position;

            // Determine current endpoint target.
            Vector3 targetPos = platform.movingToTarget ? platform.targetPosition : platform.startPosition;

            // Movement step for this frame.
            float step = platform.moveSpeed * Time.deltaTime;

            // Move the platform smoothly toward the endpoint.
            platform.platformObject.transform.position =
                Vector3.MoveTowards(platform.platformObject.transform.position, targetPos, step);

            // Compute movement delta used to apply motion to the player.
            Vector3 deltaMovement = platform.platformObject.transform.position - oldPos;

            // Detect player presence on platform and emit step sounds on transitions.
            bool wasOn = platform.playerIsOn;
            platform.playerIsOn = IsPlayerOnPlatform(platform);

            // Play step on/off SFX if state changed.
            HandlePlayerStepSounds(platform, wasOn);

            // If the player is riding the platform, apply platform movement to the player controller.
            if (platform.playerIsOn && playerMovement != null)
            {
                MovePlayerWithPlatform(deltaMovement);
            }

            // If platform reached endpoint, invert direction and play direction-change SFX.
            if (Vector3.Distance(platform.platformObject.transform.position, targetPos) < 0.05f)
            {
                platform.movingToTarget = !platform.movingToTarget;

                // Direction change feedback.
                AudioManager.instance.PlaySFX("platform_turn");
            }

            // Cache last position (useful for debugging / future extensions).
            platform.lastPosition = platform.platformObject.transform.position;
        }
    }

    // -----------------------------
    // Platform Audio Control
    // -----------------------------

    /// <summary>
    /// Handles platform audio transitions:
    /// - Start sound + start looping movement sound
    /// - Stop sound + stop looping movement sound
    /// Updates looping sound pitch/volume based on platform speed.
    /// </summary>
    private void UpdatePlatformAudio()
    {
        foreach (var platform in movingPlatforms)
        {
            // Skip invalid platforms or platforms missing an AudioSource entry.
            if (platform.platformObject == null || !platformAudioSources.ContainsKey(platform))
                continue;

            AudioSource audioSource = platformAudioSources[platform];

            // Detect start/stop transitions by comparing current isMoving vs cached wasMoving.
            if (platform.isMoving && !platform.wasMoving)
            {
                // Platform started moving.
                PlayPlatformStartSound(platform);
                platform.wasMoving = true;
            }
            else if (!platform.isMoving && platform.wasMoving)
            {
                // Platform stopped moving.
                PlayPlatformStopSound(platform);
                platform.wasMoving = false;
            }

            // If the looping movement sound is active, modulate it based on platform speed.
            if (audioSource.isPlaying && platform.isMoving)
            {
                audioSource.volume = Mathf.Clamp(platform.moveSpeed / 5f, 0.1f, 1.0f) * platformVolume;
                audioSource.pitch = Mathf.Clamp(platform.moveSpeed / 3f, 0.8f, 1.2f);
            }
        }
    }

    /// <summary>
    /// Plays step-on / step-off sounds based on player presence transition.
    /// </summary>
    private void HandlePlayerStepSounds(MovingPlatform platform, bool wasOn)
    {
        if (platform.playerIsOn && !wasOn)
        {
            // Player stepped onto the platform.
            if (playerStepOnSound != null)
            {
                AudioManager.instance.PlaySFX(playerStepOnSound, platformVolume * 0.8f);
            }
            else
            {
                AudioManager.instance.PlaySFX("player_step_on");
            }
            Debug.Log($"🔼 Player salito sulla piattaforma: {platform.platformObject.name}");
        }
        else if (!platform.playerIsOn && wasOn)
        {
            // Player stepped off the platform.
            if (playerStepOffSound != null)
            {
                AudioManager.instance.PlaySFX(playerStepOffSound, platformVolume * 0.6f);
            }
            else
            {
                AudioManager.instance.PlaySFX("player_step_off");
            }
            Debug.Log($"🔽 Player sceso dalla piattaforma: {platform.platformObject.name}");
        }

        // Store state for potential future logic (currently not used elsewhere).
        platform.wasPlayerOn = platform.playerIsOn;
    }

    /// <summary>
    /// Plays platform start one-shot and begins the looping movement sound (if clip available).
    /// </summary>
    private void PlayPlatformStartSound(MovingPlatform platform)
    {
        // One-shot start sound.
        if (platformStartSound != null)
        {
            AudioManager.instance.PlaySFX(platformStartSound, platformVolume);
        }
        else
        {
            AudioManager.instance.PlaySFX("platform_start");
        }

        // Start looping movement sound on the platform's AudioSource (if available).
        if (platformAudioSources.ContainsKey(platform) && platformMoveSound != null)
        {
            AudioSource audioSource = platformAudioSources[platform];
            audioSource.clip = platformMoveSound;
            audioSource.volume = platformVolume * 0.5f;
            audioSource.Play();
        }
    }

    /// <summary>
    /// Plays platform stop one-shot and stops the looping movement sound.
    /// </summary>
    private void PlayPlatformStopSound(MovingPlatform platform)
    {
        // One-shot stop sound.
        if (platformStopSound != null)
        {
            AudioManager.instance.PlaySFX(platformStopSound, platformVolume * 0.7f);
        }
        else
        {
            AudioManager.instance.PlaySFX("platform_stop");
        }

        // Stop looping movement sound.
        if (platformAudioSources.ContainsKey(platform))
        {
            platformAudioSources[platform].Stop();
        }
    }

    // -----------------------------
    // Player / Platform Coupling
    // -----------------------------

    /// <summary>
    /// Applies platform movement to the player by setting a "platform velocity" into MovementSystem.
    /// Also occasionally plays a sliding SFX to reinforce motion.
    /// </summary>
    private void MovePlayerWithPlatform(Vector3 deltaMovement)
    {
        if (playerMovement == null) return;

        // Convert frame delta to velocity and push it to the movement system.
        playerMovement.SetPlatformVelocity(deltaMovement / Time.deltaTime);

        // Optional: random low-probability sliding SFX when platform is moving noticeably.
        if (deltaMovement.magnitude > 0.01f && Random.Range(0, 100) < 5) // 5% chance per frame
        {
            AudioManager.instance.PlaySFX("platform_slide");
        }
    }

    /// <summary>
    /// Determines whether the player is currently standing on the given platform.
    /// Uses:
    /// - Primary check: downward raycast from player's feet to detect platform collider
    /// - Backup check: bounds overlap + vertical distance + grounded check
    /// </summary>
    private bool IsPlayerOnPlatform(MovingPlatform platform)
    {
        if (playerController == null || playerTransform == null || platform.platformCollider == null)
            return false;

        // Primary method: raycast from player feet downward.
        Vector3 playerFeetPosition = playerTransform.position + Vector3.down * (playerController.height / 2f - 0.1f);
        float raycastDistance = 0.5f;
        RaycastHit hit;

        if (Physics.Raycast(playerFeetPosition, Vector3.down, out hit, raycastDistance))
        {
            if (hit.collider == platform.platformCollider)
            {
                Debug.DrawRay(playerFeetPosition, Vector3.down * hit.distance, Color.green);
                return true;
            }
        }

        // Backup method: proximity check using platform bounds.
        Bounds platformBounds = platform.platformCollider.bounds;
        Vector3 playerPos = playerTransform.position;

        // Slightly expand bounds to compensate for small inaccuracies.
        Bounds extendedBounds = new Bounds(platformBounds.center, platformBounds.size * 1.2f);

        bool isAbovePlatform =
            playerPos.x >= extendedBounds.min.x && playerPos.x <= extendedBounds.max.x &&
            playerPos.z >= extendedBounds.min.z && playerPos.z <= extendedBounds.max.z;

        // Check vertical proximity to the top of the platform.
        float verticalDistance = Mathf.Abs(playerPos.y - platformBounds.max.y);
        bool isCloseVertically = verticalDistance < 1.0f;

        // Require grounded to reduce false positives while jumping/falling.
        return isAbovePlatform && isCloseVertically && playerMovement.IsGrounded;
    }

    // -----------------------------
    // Lever Integration
    // -----------------------------

    /// <summary>
    /// Lever callback: if the configured activation lever is activated and the tower isn't fixed yet,
    /// triggers tower fixing workflow.
    /// </summary>
    private void OnLeverStateChanged(LeverInteractable lever)
    {
        if (lever == activationLever && lever.IsActivated && !isFixed)
        {
            // WalkTower-specific activation feedback.
            AudioManager.instance.PlaySFX("walk_tower_activate");

            // Fix tower (will play base tower sounds + WalkTower extras in override).
            FixTower();
        }
    }

    // -----------------------------
    // Tower Fix Override
    // -----------------------------

    /// <summary>
    /// Overrides base FixTower to add WalkTower-specific behavior:
    /// - Calls base FixTower (updates state, base tower audio, events, etc.)
    /// - Enables flames visuals
    /// - Triggers extra SFX specific to platform activation
    /// </summary>
    protected override void FixTower()
    {
        // Call base logic first (state + base audio + event).
        base.FixTower();

        // Enable visuals tied to activation.
        SetFlamesActive(true);

        // Additional WalkTower-specific activation sound.
        AudioManager.instance.PlaySFX("platforms_activate");

        Debug.Log($"✅ WalkTower fissata: {gameObject.name}");
    }

    /// <summary>
    /// Enables/disables flame GameObjects and optionally plays a 3D ignition sound when enabling.
    /// </summary>
    private void SetFlamesActive(bool active)
    {
        foreach (var flame in activationFlames)
        {
            if (flame != null)
            {
                flame.SetActive(active);

                // When activating flames, play spatial ignition SFX at flame position.
                if (active)
                {
                    AudioManager.instance.PlaySoundEffect3D("flame_ignite", flame.transform.position);
                }
            }
        }
    }

    // -----------------------------
    // Editor / Debug Utilities
    // -----------------------------

    /// <summary>
    /// Editor context menu: tests a subset of platform sounds (start/move).
    /// </summary>
    [ContextMenu("Test Platform Sounds")]
    public void TestPlatformSounds()
    {
        Debug.Log("🔊 Testing platform sounds...");

        if (platformStartSound != null)
        {
            AudioManager.instance.PlaySFX(platformStartSound, platformVolume);
        }

        if (platformMoveSound != null && movingPlatforms.Count > 0)
        {
            AudioManager.instance.PlaySFX(platformMoveSound, platformVolume * 0.5f);
        }
    }

    /// <summary>
    /// Editor context menu: tests player step on/off sounds.
    /// </summary>
    [ContextMenu("Test Step Sounds")]
    public void TestStepSounds()
    {
        Debug.Log("🔊 Testing step sounds...");

        if (playerStepOnSound != null)
        {
            AudioManager.instance.PlaySFX(playerStepOnSound, platformVolume);
        }

        if (playerStepOffSound != null)
        {
            AudioManager.instance.PlaySFX(playerStepOffSound, platformVolume);
        }
    }

    /// <summary>
    /// Editor context menu: toggles movement on/off for all platforms.
    /// </summary>
    [ContextMenu("Toggle Platform Movement")]
    public void TogglePlatformMovement()
    {
        foreach (var platform in movingPlatforms)
        {
            platform.isMoving = !platform.isMoving;
        }

        // NOTE: This assumes at least one platform exists; consider guarding to avoid index errors.
        Debug.Log($"🔁 Platform movement toggled: {movingPlatforms[0].isMoving}");
    }

    /// <summary>
    /// Editor context menu: prints platform debug state and whether the player is resolved.
    /// </summary>
    [ContextMenu("Debug Platform States")]
    public void DebugPlatformStates()
    {
        Debug.Log("=== 🏗️ WALK TOWER DEBUG ===");
        Debug.Log($"Player trovato: {playerFound}");
        Debug.Log($"Platforms: {movingPlatforms.Count}");

        foreach (var platform in movingPlatforms)
        {
            if (platform.platformObject != null)
            {
                Debug.Log($"Platform: {platform.platformObject.name}");
                Debug.Log($"  - Moving: {platform.isMoving}, Player On: {platform.playerIsOn}");
            }
        }
    }

    // -----------------------------
    // Cleanup
    // -----------------------------

    /// <summary>
    /// Ensures:
    /// - Base tower cleanup is performed
    /// - Platform looping audio sources are stopped
    /// - Lever event subscription is removed
    /// </summary>
    protected override void OnDestroy()
    {
        base.OnDestroy();

        // Stop any looping platform sounds.
        foreach (var audioSource in platformAudioSources.Values)
        {
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
        }

        // Unsubscribe from lever events to prevent dangling delegates.
        if (activationLever != null)
        {
            activationLever.OnLeverStateChanged -= OnLeverStateChanged;
        }

        Debug.Log("🔇 WalkTower audio cleaned up");
    }

    // -----------------------------
    // Gizmos (Editor Visualization)
    // -----------------------------

    /// <summary>
    /// Draws gizmos in the editor to visualize:
    /// - platform start position (blue)
    /// - platform target position (red)
    /// - movement line (green)
    /// - platform collider bounds (yellow if playerIsOn)
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        foreach (var platform in movingPlatforms)
        {
            if (platform.platformObject != null)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawWireCube(platform.startPosition, Vector3.one * 0.3f);

                Gizmos.color = Color.red;
                Gizmos.DrawWireCube(platform.targetPosition, Vector3.one * 0.3f);

                Gizmos.color = Color.green;
                Gizmos.DrawLine(platform.startPosition, platform.targetPosition);

                Collider col = platform.platformObject.GetComponent<Collider>();
                if (col != null)
                {
                    Gizmos.color = platform.playerIsOn ? Color.yellow : Color.white;
                    Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
                }
            }
        }
    }

    // -----------------------------
    // Forced Fix (Scripted / Debug)
    // -----------------------------

    /// <summary>
    /// Forces WalkTower completion without normal interaction.
    /// Intended for debug tools, save/load restore, or scripted quest completion.
    /// 
    /// NOTE:
    /// This method hides (does not override) HarmonicTower.ForceFixTower because the base method is virtual,
    /// but this signature is not marked override. If you want polymorphic behavior, consider using:
    /// public override void ForceFixTower()
    /// </summary>
    public void ForceFixTower()
    {
        if (IsFixed) return;

        Debug.Log("🔧 FORCE FIXING WALK TOWER");

        // Enable activation visuals immediately.
        SetFlamesActive(true);

        // Ensure the activation lever is activated for consistency (if present).
        if (activationLever != null && !activationLever.IsActivated)
        {
            activationLever.ActivateLever();
        }

        // WalkTower activation feedback.
        AudioManager.instance.PlaySFX("walk_tower_activate");

        // Fix tower (will call base FixTower + this override extras).
        FixTower();
    }
}
