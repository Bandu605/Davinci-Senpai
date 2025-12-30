// -----------------------------------------------------------------------------------------
// File: Script/Enemy/ChasingEnemy.cs
// Version: betha 1.1.0
// Modified By: Ivan, Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Advanced enemy AI controller that combines patrolling, chasing, and combat initiation behaviors.
/// Features vision detection, obstacle avoidance, and seamless transitions between behavior states.
/// Integrates with RoamingEnemy for battle system compatibility and EnemyBattleCoordinator for global battle management.
/// </summary>
/// <remarks>
/// This component requires RoamingEnemy for proper battle integration and SphereCollider for trigger detection.
/// Implements a three-state behavior system (Patrol, Chase, Recover) with smooth transitions.
/// Uses raycasting and sphere casting for environmental awareness and obstacle detection.
/// </remarks>
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(RoamingEnemy))]
public class ChasingEnemy : MonoBehaviour
{
    [Header("Component References")]
    [Tooltip("Reference to RoamingEnemy component for battle system integration")]
    [SerializeField] private RoamingEnemy roaming;

    [Tooltip("Sphere trigger collider for roaming detection zone")]
    [SerializeField] private SphereCollider roamingTrigger;

    [Tooltip("Reference to player transform for targeting and chasing")]
    [SerializeField] private Transform player;

    [Tooltip("Animator component for controlling enemy movement animations")]
    [SerializeField] private Animator animator;

    [Header("Animator Parameter Names")]
    [Tooltip("Animator boolean parameter name for walking animation state")]
    [SerializeField] private string isWalking = "IsWalking";

    [Tooltip("Animator boolean parameter name for running animation state")]
    [SerializeField] private string isRunning = "IsRunning";

    [Tooltip("Animator boolean parameter name for sleeping animation state")]
    [SerializeField] private string isSleeping = "IsSleeping";

    [Header("Vision Detection")]
    [Tooltip("Maximum distance at which enemy can detect the player")]
    [SerializeField] private float viewDistance = 12f;

    [Tooltip("Field of view angle in degrees (10-180) for player detection")]
    [SerializeField, Range(10f, 180f)] private float fovDegrees = 110f;

    [Tooltip("Layer mask for obstacles that block vision (walls, environment objects - EXCLUDE Player)")]
    [SerializeField] private LayerMask obstacleVisionMask;

    [Header("Chase Behavior")]
    [Tooltip("Movement speed during chase mode")]
    [SerializeField] private float chaseSpeed = 6.8f;

    [Tooltip("Distance threshold at which battle is triggered when chasing player")]
    [SerializeField] private float battleDistance = 2.0f;

    [Tooltip("Rotation speed during chase mode for smooth player tracking")]
    [SerializeField] private float rotateSpeed = 600f;

    [Tooltip("Time in seconds enemy continues chasing after losing sight of player")]
    [SerializeField] private float chaseMemorySeconds = 1.5f;

    [Header("Collision Detection")]
    [Tooltip("Radius of sphere used for obstacle detection collisions")]
    [SerializeField] private float sphereRadius = 0.35f;

    [Tooltip("Forward detection distance for obstacle avoidance")]
    [SerializeField] private float forwardCheckDistance = 1.0f;

    [Tooltip("Layer mask for solid obstacles that block movement (walls, objects - avoid Everything)")]
    [SerializeField] private LayerMask obstacleMoveMask;

    [Header("Patrol Behavior")]
    [Tooltip("Movement speed during patrol mode")]
    [SerializeField] private float patrolSpeed = 1.6f;

    [Tooltip("Rotation speed during patrol mode for direction changes")]
    [SerializeField] private float turnSpeed = 240f;

    [Tooltip("Minimum time between random direction changes during patrol")]
    [SerializeField] private float changeDirMinSeconds = 1.2f;

    [Tooltip("Maximum time between random direction changes during patrol")]
    [SerializeField] private float changeDirMaxSeconds = 2.5f;

    [Header("Recovery Behavior")]
    [Tooltip("Pause duration in seconds before starting recovery turn")]
    [SerializeField] private float recoverPauseSeconds = 0.25f;

    [Tooltip("Angular step in degrees for scanning free directions during recovery")]
    [SerializeField] private float scanStepDegrees = 20f;

    [Tooltip("Scanning distance for checking free directions during recovery")]
    [SerializeField] private float scanDistance = 1.2f;

    [Header("Debug Settings")]
    [Tooltip("Enable detailed logging for debugging enemy behavior")]
    [SerializeField] private bool debugLogs = true;

    /// <summary>
    /// Enumeration defining enemy behavior states.
    /// Controls AI logic flow and animation states.
    /// </summary>
    private enum Mode { Patrol, Chase, Recover }

    /// <summary>
    /// Current behavior mode of the enemy.
    /// Determines which update logic path to follow.
    /// </summary>
    private Mode _mode = Mode.Patrol;

    /// <summary>
    /// Timer for random direction changes during patrol mode.
    /// Counts up to _dirTimerTarget before changing direction.
    /// </summary>
    private float _dirTimer;

    /// <summary>
    /// Target time for next random direction change during patrol.
    /// Randomized between changeDirMinSeconds and changeDirMaxSeconds.
    /// </summary>
    private float _dirTimerTarget;

    /// <summary>
    /// Timer tracking how long player has been out of sight during chase.
    /// Triggers mode transition back to patrol when exceeding chaseMemorySeconds.
    /// </summary>
    private float _lostSightTimer;

    /// <summary>
    /// Direction vector for recovery mode navigation around obstacles.
    /// </summary>
    private Vector3 _recoverDir;

    /// <summary>
    /// Timer for recovery mode pause before turning.
    /// </summary>
    private float _recoverTimer;

    /// <summary>
    /// Initializes component references and sets up initial enemy state.
    /// Configures RoamingEnemy integration and player reference.
    /// </summary>
    /// <remarks>
    /// Automatically finds missing components and sets up proper integration with RoamingEnemy.
    /// Disables auto-trigger on player enter to prevent interference with chasing logic.
    /// </remarks>
    private void Awake()
    {
        // Find and assign required components if not set in inspector
        if (roaming == null) roaming = GetComponent<RoamingEnemy>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        // Find player transform if not assigned
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        // ✅ Get the CORRECT trigger from roaming
        roamingTrigger = roaming != null ? roaming.TriggerZone : null;

        // ✅ CRITICAL: chasing enemy should NOT auto-trigger on zone enter
        if (roaming != null) roaming.autoTriggerOnPlayerEnter = false;

        // Initialize patrol behavior
        PickNewDirTime();
        SetAnim(true, false, false);

        Log($"Awake. TriggerZone={(roamingTrigger != null ? roamingTrigger.name : "NULL")} player={(player != null ? player.name : "NULL")}");
    }

    /// <summary>
    /// Main update loop handling enemy behavior state transitions and mode-specific logic.
    /// Processes vision detection, state switching, and calls appropriate behavior tick methods.
    /// </summary>
    private void Update()
    {
        // Skip update if battle is active or player reference missing
        if (roaming != null && roaming.battleStarted) return;
        if (player == null) return;

        // Check if enemy can see player
        bool sees = CanSeePlayer();

        // Handle vision-based state transitions (except during recovery)
        if (_mode != Mode.Recover)
        {
            if (sees)
            {
                _lostSightTimer = 0f;
                if (_mode != Mode.Chase) SetMode(Mode.Chase, "Player spotted");
            }
            else if (_mode == Mode.Chase)
            {
                _lostSightTimer += Time.deltaTime;
                if (_lostSightTimer >= chaseMemorySeconds)
                {
                    SetMode(Mode.Patrol, "Lost sight too long");
                    _lostSightTimer = 0f;
                }
            }
        }

        // Execute behavior based on current mode
        if (_mode == Mode.Chase) ChaseTick();
        else if (_mode == Mode.Recover) RecoverTick();
        else PatrolTick();
    }

    /// <summary>
    /// Patrol behavior logic - random wandering with obstacle detection.
    /// Handles movement, direction changes, and transitions to recovery when blocked.
    /// </summary>
    private void PatrolTick()
    {
        SetAnim(true, false, false);

        // Check for forward obstacles and enter recovery if blocked
        if (IsForwardBlocked(forwardCheckDistance))
        {
            EnterRecover();
            return;
        }

        // Handle random direction changes based on timer
        _dirTimer += Time.deltaTime;
        if (_dirTimer >= _dirTimerTarget)
        {
            _dirTimer = 0f;
            PickNewDirTime();
            TurnRandom();
        }

        // Move forward at patrol speed
        transform.position += transform.forward * (patrolSpeed * Time.deltaTime);
    }

    /// <summary>
    /// Chase behavior logic - pursuing player with battle initiation.
    /// Handles player tracking, movement, obstacle avoidance, and battle triggering.
    /// </summary>
    private void ChaseTick()
    {
        SetAnim(false, true, false);

        // Calculate vector to player (ignore vertical component)
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        // Rotate towards player
        if (toPlayer.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotateSpeed * Time.deltaTime);
        }

        // Check for forward obstacles and enter recovery if blocked
        if (IsForwardBlocked(forwardCheckDistance))
        {
            EnterRecover();
            return;
        }

        // Move forward at chase speed
        transform.position += transform.forward * (chaseSpeed * Time.deltaTime);

        // Trigger battle if within battle distance and battle not already started
        if (dist <= battleDistance && roaming != null && !roaming.battleStarted)
        {
            Log($"BATTLE TRIGGER dist={dist:F2}");

            // Notify global battle coordinator
            if (EnemyBattleCoordinator.Instance != null)
                EnemyBattleCoordinator.Instance.TriggerBattle();

            // ✅ Start battle through roaming system
            roaming.battleStarted = true;
        }
    }

    /// <summary>
    /// Initiates recovery mode when enemy encounters an obstacle.
    /// Sets up recovery direction finding and enters recovery state.
    /// </summary>
    private void EnterRecover()
    {
        SetMode(Mode.Recover, "Blocked -> recover");
        _recoverTimer = 0f;
        _recoverDir = FindBestFreeDirection();
    }

    /// <summary>
    /// Recovery behavior logic - navigating around obstacles.
    /// Handles pause duration, rotation towards free direction, and transition back to chase.
    /// </summary>
    private void RecoverTick()
    {
        _recoverTimer += Time.deltaTime;
        if (_recoverTimer < recoverPauseSeconds) return;

        // If no recovery direction found, pick a random one
        if (_recoverDir.sqrMagnitude < 0.001f)
            _recoverDir = Quaternion.Euler(0f, Random.Range(-180f, 180f), 0f) * transform.forward;

        // Rotate towards recovery direction
        Quaternion targetRot = Quaternion.LookRotation(_recoverDir, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);

        // Return to chase mode when rotation is complete
        if (Quaternion.Angle(transform.rotation, targetRot) < 8f)
            SetMode(Mode.Chase, "Recover done");
    }

    /// <summary>
    /// Determines if enemy can see the player based on distance, field of view, and obstacles.
    /// </summary>
    /// <returns>True if player is visible, false otherwise.</returns>
    /// <remarks>
    /// Checks three conditions:
    /// 1. Distance within viewDistance
    /// 2. Player within field of view angle
    /// 3. No obstacles blocking line of sight
    /// Uses raycasting for obstacle detection with obstacleVisionMask.
    /// </remarks>
    private bool CanSeePlayer()
    {
        Vector3 origin = transform.position + Vector3.up * 1.2f;
        Vector3 target = player.position + Vector3.up * 1.0f;

        Vector3 toTarget = target - origin;
        float dist = toTarget.magnitude;
        if (dist > viewDistance) return false;

        Vector3 dir = toTarget.normalized;
        float angle = Vector3.Angle(transform.forward, dir);
        if (angle > (fovDegrees * 0.5f)) return false;

        // Check for walls/obstacles blocking vision
        if (Physics.Linecast(origin, target, obstacleVisionMask, QueryTriggerInteraction.Ignore))
            return false;

        return true;
    }

    /// <summary>
    /// Checks if forward movement is blocked by obstacles.
    /// </summary>
    /// <param name="distance">Forward check distance.</param>
    /// <returns>True if obstacle detected, false otherwise.</returns>
    /// <remarks>
    /// Uses sphere casting for accurate obstacle detection.
    /// Filters results based on obstacleMoveMask layer mask.
    /// Logs detailed debug information when debugLogs is enabled.
    /// </remarks>
    private bool IsForwardBlocked(float distance)
    {
        Vector3 origin = transform.position + Vector3.up * 0.4f;
        Vector3 dir = transform.forward;

        if (!Physics.SphereCast(origin, sphereRadius, dir, out RaycastHit hit, distance, obstacleMoveMask, QueryTriggerInteraction.Ignore))
            return false;

        if (hit.collider == null) return false;
        if (!hit.collider.enabled) return false;
        if (hit.collider.isTrigger) return false;

        if (debugLogs)
            Debug.Log($"[ChasingEnemy:{name}] BLOCKED by {hit.collider.name} (Layer {LayerMask.LayerToName(hit.collider.gameObject.layer)})");

        return true;
    }

    /// <summary>
    /// Scans for free directions around obstacles during recovery.
    /// </summary>
    /// <returns>Normalized direction vector towards free space, or zero vector if none found.</returns>
    /// <remarks>
    /// Scans in angular steps around current forward direction.
    /// Returns first unblocked direction found during scanning.
    /// Uses sphere casting with scanDistance for direction validation.
    /// </remarks>
    private Vector3 FindBestFreeDirection()
    {
        Vector3 origin = transform.position + Vector3.up * 0.4f;

        // Scan in increasing angles from forward direction
        for (float a = 0f; a <= 180f; a += scanStepDegrees)
        {
            Vector3 d1 = Quaternion.Euler(0f, a, 0f) * transform.forward;
            if (!Physics.SphereCast(origin, sphereRadius, d1, out _, scanDistance, obstacleMoveMask, QueryTriggerInteraction.Ignore))
                return d1.normalized;

            Vector3 d2 = Quaternion.Euler(0f, -a, 0f) * transform.forward;
            if (!Physics.SphereCast(origin, sphereRadius, d2, out _, scanDistance, obstacleMoveMask, QueryTriggerInteraction.Ignore))
                return d2.normalized;
        }

        return Vector3.zero;
    }

    /// <summary>
    /// Performs random turn during patrol mode.
    /// </summary>
    /// <remarks>
    /// Rotates enemy by random yaw angle between -140 and 140 degrees.
    /// Uses turnSpeed for smooth rotation.
    /// </remarks>
    private void TurnRandom()
    {
        float yaw = Random.Range(-140f, 140f);
        Quaternion target = Quaternion.Euler(0f, transform.eulerAngles.y + yaw, 0f);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    /// <summary>
    /// Randomizes the timer target for next direction change during patrol.
    /// </summary>
    private void PickNewDirTime() => _dirTimerTarget = Random.Range(changeDirMinSeconds, changeDirMaxSeconds);

    /// <summary>
    /// Updates animator boolean parameters based on movement state.
    /// </summary>
    /// <param name="walking">Whether walking animation should be active.</param>
    /// <param name="running">Whether running animation should be active.</param>
    /// <param name="sleeping">Whether sleeping animation should be active.</param>
    /// <remarks>
    /// Only updates animator if reference is valid.
    /// Parameters are set using the serialized string names.
    /// </remarks>
    private void SetAnim(bool walking, bool running, bool sleeping)
    {
        if (animator == null) return;
        animator.SetBool(isWalking, walking);
        animator.SetBool(isRunning, running);
        animator.SetBool(isSleeping, sleeping);
    }

    /// <summary>
    /// Transitions enemy to new behavior mode with logging.
    /// </summary>
    /// <param name="m">Target mode to transition to.</param>
    /// <param name="reason">Descriptive reason for mode change (used in debug logs).</param>
    private void SetMode(Mode m, string reason)
    {
        if (_mode == m) return;
        _mode = m;
        Log($"MODE -> {_mode} ({reason})");
    }

    /// <summary>
    /// Conditional logging method for debug information.
    /// </summary>
    /// <param name="msg">Message to log.</param>
    /// <remarks>
    /// Only logs if debugLogs setting is enabled.
    /// Includes enemy name in log message for identification.
    /// </remarks>
    private void Log(string msg)
    {
        if (!debugLogs) return;
        Debug.Log($"[ChasingEnemy:{name}] {msg}");
    }
}