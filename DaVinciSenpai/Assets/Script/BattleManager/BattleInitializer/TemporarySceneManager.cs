// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/TemporarySceneManager.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI; // Non sempre serve, ma ok

/// <summary>
/// Manages loading and unloading of the BattleArena scene additively over the roaming scene.
/// Handles scene transitions, component state preservation, and prevents multiple concurrent loads.
/// 
/// CRITICAL FIX (triple loading after save/load):
/// After loading a game, multiple systems could call StartBattle in the same frame.
/// The previous guard was only "isTempSceneLoaded", which becomes true ONLY at the end of the load coroutine.
/// This allowed 2-3 coroutines to start -> 2-3 BattleArena additive loads.
/// 
/// Solution: isBattleTransitionInProgress is set TRUE immediately at the first StartBattle call.
/// All subsequent calls are ignored until unload and reset.
/// </summary>
public class TemporarySceneManager : MonoBehaviour
{
    // ===== SINGLETON PATTERN =====

    /// <summary>
    /// Singleton instance for global access.
    /// </summary>
    public static TemporarySceneManager Instance { get; private set; }

    // ===== SCENE CONFIGURATION =====

    [Header("Scene Configuration")]
    public string temporarySceneName = "BattleArena"; // Name of the battle scene to load additively

    [Header("Main Scene Objects (Roaming)")]
    public string mainSceneCameraName = "PlayerCamera"; // Main camera in roaming scene
    public string playerObjectName = "Shito";           // Player GameObject name in roaming scene

    [Header("Optional: If you have a single root of roaming world, put it here")]
    public GameObject roamingWorldRootGO; // Optional root GameObject for the entire roaming world

    [Header("Battle Camera (in BattleArena)")]
    public string battleCameraName = "MainCamera"; // Camera name in the battle scene

    // ===== BATTLE DATA =====

    /// <summary>
    /// Used by BattleArenaInitializer (and others) to know which heroes to spawn.
    /// DO NOT REMOVE: it's referenced by other scripts.
    /// </summary>
    public List<CharacterData> PartyToSpawn { get; private set; } = new List<CharacterData>();

    // ===== STATE FLAGS =====

    private bool isTempSceneLoaded = false;              // Whether battle scene is currently loaded

    // FIX: blocks multiple calls while loading/transition is in progress
    private bool isBattleTransitionInProgress = false;

    // ===== SCENE STATE PRESERVATION =====

    private string originalSceneName;                    // Name of the original roaming scene

    // Cached roaming references
    private Camera originalCamera;                       // Main camera in roaming scene
    private float originalCameraDepth;                   // Original depth value of the roaming camera
    private GameObject playerObject;                     // Player GameObject reference
    private Rigidbody playerRigidbody;                   // Player's Rigidbody component
    private CharacterController playerCharacterController; // Player's CharacterController component

    private EventSystem originalEventSystem;             // EventSystem in the roaming scene

    // We cache & restore disabled components
    private readonly List<Behaviour> disabledBehaviours = new List<Behaviour>(); // Behaviours disabled during battle
    private bool roamingWorldWasActive;                  // Whether roaming world root was active before battle

    // Saves the ORIGINAL player position in the MAIN scene
    private Vector3 originalPlayerWorldPosition;         // Player's world position before battle
    private Quaternion originalPlayerWorldRotation;      // Player's world rotation before battle

    // ===== INITIALIZATION =====

    /// <summary>
    /// Initializes the singleton instance and makes the GameObject persistent.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // ===== BATTLE START =====

    /// <summary>
    /// Starts the battle: prepares enemy party and player party, then transitions and loads additive scene.
    /// </summary>
    /// <param name="enemyParty">List of enemies to fight in the battle</param>
    public void StartBattle(List<EnemyCharacter> enemyParty)
    {
        // FIX: blocks multiple calls (even if isTempSceneLoaded isn't yet true)
        if (isTempSceneLoaded || isBattleTransitionInProgress)
        {
            // Debug useful if you want to understand how many calls arrive
            // Debug.Log($"[TemporarySceneManager] StartBattle IGNORED. tempLoaded={isTempSceneLoaded} inProgress={isBattleTransitionInProgress}");
            return;
        }

        // If empty requests arrive, don't start and free the flag
        if (enemyParty == null || enemyParty.Count == 0)
        {
            Debug.LogError("[TemporarySceneManager] StartBattle called with empty enemyParty!");
            isBattleTransitionInProgress = false;
            return;
        }

        // IMPORTANT: set immediately (before any coroutine)
        isBattleTransitionInProgress = true;

        // 1) Enemy party
        EnemyPartyManager.ClearParty();
        foreach (var enemy in enemyParty)
        {
            EnemyPartyManager.AddEnemyToParty(enemy);
        }

        // 2) Player party
        if (PartyManager.Instance != null)
        {
            PartyToSpawn = PartyManager.Instance.GetActivePartyMembers();
            BattleData.PartyToSpawn = PartyToSpawn;
        }
        else
        {
            Debug.LogError("[TemporarySceneManager] PartyManager.Instance NULL - PartyToSpawn not set!");
            PartyToSpawn = new List<CharacterData>();
            // Not aborting necessarily: maybe you want to open empty battle anyway,
            // but if you prefer to abort, uncomment:
            // isBattleTransitionInProgress = false;
            // return;
        }

        BeginSceneTransition();
    }

    // ===== SCENE TRANSITION =====

    /// <summary>
    /// Begins the transition to the battle scene by disabling roaming systems and saving state.
    /// </summary>
    private void BeginSceneTransition()
    {
        // Double safety: if someone calls BeginSceneTransition directly
        if (isTempSceneLoaded)
        {
            return;
        }

        originalSceneName = SceneManager.GetActiveScene().name;

        // Cursor for battle
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Disable roaming EventSystem
        originalEventSystem = EventSystem.current;
        if (originalEventSystem != null)
        {
            originalEventSystem.gameObject.SetActive(false);
            Debug.Log("🛑 Roaming EventSystem DISABLED for battle.");
        }

        // Stop roaming gameplay systems
        DisableRoamingSystems();

        // Optional: freeze whole roaming world root
        if (roamingWorldRootGO != null)
        {
            roamingWorldWasActive = roamingWorldRootGO.activeSelf;
            roamingWorldRootGO.SetActive(false);
        }

        // Disable roaming camera
        var cameraGO = GameObject.Find(mainSceneCameraName);
        if (cameraGO != null)
        {
            originalCamera = cameraGO.GetComponent<Camera>();
            if (originalCamera != null)
            {
                originalCameraDepth = originalCamera.depth;
                originalCamera.depth = -100f;
                originalCamera.gameObject.SetActive(false);
            }
        }

        // FIND AND SAVE THE PLAYER IN THE MAIN SCENE
        playerObject = GameObject.Find(playerObjectName);
        if (playerObject != null)
        {
            // SAVE the GLOBAL coordinates (world position) of the player
            originalPlayerWorldPosition = playerObject.transform.position;
            originalPlayerWorldRotation = playerObject.transform.rotation;

            Debug.Log($"🛑 Player found in main scene. World position: {originalPlayerWorldPosition}");
            Debug.Log($"🛑 Player Y in main scene: {originalPlayerWorldPosition.y}");

            playerRigidbody = playerObject.GetComponent<Rigidbody>();
            playerCharacterController = playerObject.GetComponent<CharacterController>();

            if (playerRigidbody != null)
            {
                playerRigidbody.isKinematic = true;
                // Note: in some Unity it's velocity, in your project you have linearVelocity.
                // If it gives error, replace with playerRigidbody.velocity = Vector3.zero;
                playerRigidbody.linearVelocity = Vector3.zero;
            }

            if (playerCharacterController != null)
            {
                playerCharacterController.enabled = false;
            }

            playerObject.SetActive(false);
        }
        else
        {
            Debug.LogError($"❌ Cannot find player '{playerObjectName}' in main scene!");
        }

        // IMPORTANT: if scene is already loaded for some reason, don't reload it
        var already = SceneManager.GetSceneByName(temporarySceneName);
        if (already.IsValid() && already.isLoaded)
        {
            Debug.LogWarning($"[TemporarySceneManager] Scene '{temporarySceneName}' already loaded. Skipping LoadSceneAsync.");
            SceneManager.SetActiveScene(already);
            isTempSceneLoaded = true;
            // Stay inProgress until unload, to block further StartBattle calls.
            return;
        }

        StartCoroutine(LoadSceneAdditiveRoutine());
    }

    /// <summary>
    /// Disables specific roaming systems to prevent interference during battle.
    /// </summary>
    private void DisableRoamingSystems()
    {
        disabledBehaviours.Clear();
        var allBehaviours = FindObjectsOfType<MonoBehaviour>(true);

        foreach (var mb in allBehaviours)
        {
            if (mb == null) continue;
            var typeName = mb.GetType().Name;

            if (typeName == "InputSystem" ||
                typeName == "PriorityInteractionManager" ||
                typeName == "InteractionAura" ||
                typeName == "RoamingEnemy" ||
                typeName == "ChasingEnemy")
            {
                if (mb.enabled)
                {
                    mb.enabled = false;
                    disabledBehaviours.Add(mb);
                }
            }
        }
    }

    // ===== SCENE LOADING =====

    /// <summary>
    /// Coroutine that loads the battle scene additively.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution</returns>
    private IEnumerator LoadSceneAdditiveRoutine()
    {
        // If while waiting someone has already loaded the scene, avoid duplicates
        var pre = SceneManager.GetSceneByName(temporarySceneName);
        if (pre.IsValid() && pre.isLoaded)
        {
            SceneManager.SetActiveScene(pre);
            isTempSceneLoaded = true;
            Debug.Log($"[TemporarySceneManager] '{temporarySceneName}' was already loaded before coroutine. Using it.");
            yield break;
        }

        AsyncOperation op = SceneManager.LoadSceneAsync(temporarySceneName, LoadSceneMode.Additive);
        if (op == null)
        {
            Debug.LogError($"[TemporarySceneManager] LoadSceneAsync returned null for '{temporarySceneName}'");
            // Unblock to allow retry
            isBattleTransitionInProgress = false;
            yield break;
        }

        yield return op;

        var tempScene = SceneManager.GetSceneByName(temporarySceneName);
        if (!tempScene.IsValid())
        {
            Debug.LogError($"[TemporarySceneManager] Scene '{temporarySceneName}' not valid!");
            // Unblock to allow retry
            isBattleTransitionInProgress = false;
            yield break;
        }

        SceneManager.SetActiveScene(tempScene);
        isTempSceneLoaded = true;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        EnsureBattleCameraHasPhysicsRaycaster();
        EnsureAudioListenerInBattle();

        if (BattleSystem.BattleItemManager.Instance != null)
        {
            BattleSystem.BattleItemManager.Instance.RebuildFromPlayerInventory();
        }

        Debug.Log("[TemporarySceneManager] Battle scene ready.");
        // Note: We DON'T call BeginBattle on the initializer: in your project it doesn't exist.
        // Initialization happens from BattleArenaInitializer/OnEnable/Start as you already do.
    }

    /// <summary>
    /// Ensures the battle camera has a PhysicsRaycaster for input handling.
    /// </summary>
    private void EnsureBattleCameraHasPhysicsRaycaster()
    {
        var camGO = GameObject.Find(battleCameraName);
        if (camGO == null) return;

        var cam = camGO.GetComponent<Camera>();
        if (cam == null) return;

        var pr = camGO.GetComponent<PhysicsRaycaster>();
        if (pr == null)
        {
            camGO.AddComponent<PhysicsRaycaster>();
        }
    }

    /// <summary>
    /// Ensures there's an active AudioListener in the battle scene.
    /// </summary>
    private void EnsureAudioListenerInBattle()
    {
        var listeners = FindObjectsOfType<AudioListener>(true);
        foreach (var l in listeners)
        {
            if (l.isActiveAndEnabled) return;
        }

        var battleCamGO = GameObject.Find(battleCameraName);
        if (battleCamGO != null)
        {
            var al = battleCamGO.GetComponent<AudioListener>();
            if (al == null)
            {
                al = battleCamGO.AddComponent<AudioListener>();
            }
            al.enabled = true;
            return;
        }

        var audioGo = new GameObject("AudioListener (Runtime)");
        audioGo.AddComponent<AudioListener>();
    }

    // ===== BATTLE END & SCENE UNLOAD =====

    /// <summary>
    /// Method called by BattleEndState (and others) to unload the scene.
    /// DO NOT rename: it's referenced.
    /// </summary>
    public void UnloadTemporaryScene()
    {
        if (!isTempSceneLoaded) return;
        StartCoroutine(UnloadSceneRoutine());
    }

    /// <summary>
    /// Coroutine that unloads the battle scene and restores the roaming scene state.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution</returns>
    private IEnumerator UnloadSceneRoutine()
    {
        // Unload additive scene
        yield return SceneManager.UnloadSceneAsync(temporarySceneName);

        // Restore cursor
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        // Restore roaming EventSystem
        if (originalEventSystem != null)
        {
            originalEventSystem.gameObject.SetActive(true);
            Debug.Log("▶️ Roaming EventSystem RESTORED.");
        }

        // Restore roaming camera
        if (originalCamera != null)
        {
            originalCamera.depth = originalCameraDepth;
            originalCamera.gameObject.SetActive(true);
        }

        // Restore roaming world root
        if (roamingWorldRootGO != null)
        {
            roamingWorldRootGO.SetActive(roamingWorldWasActive);
        }

        // Restore disabled behaviours
        for (int i = 0; i < disabledBehaviours.Count; i++)
        {
            var b = disabledBehaviours[i];
            if (b != null)
            {
                b.enabled = true;
            }
        }
        disabledBehaviours.Clear();

        // RESTORE THE PLAYER TO THE CORRECT POSITION
        if (playerObject != null)
        {
            Debug.Log($"▶️ Restoring player. Original saved position: {originalPlayerWorldPosition}");

            Vector3 spawnPosition = originalPlayerWorldPosition + Vector3.up * 2f;

            if (spawnPosition.y < 0.5f)
            {
                Debug.LogWarning($"⚠️ Spawn position has negative Y: {spawnPosition.y}. Correcting to y=2");
                spawnPosition.y = 2f;
            }

            playerObject.SetActive(true);

            playerObject.transform.position = spawnPosition;
            playerObject.transform.rotation = originalPlayerWorldRotation;

            yield return null;

            playerObject.transform.position = spawnPosition;

            if (playerRigidbody != null)
            {
                playerRigidbody.isKinematic = false;
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
                playerRigidbody.Sleep();
                playerRigidbody.WakeUp();
            }

            if (playerCharacterController != null)
            {
                playerCharacterController.enabled = true;
            }

            Debug.Log($"✅ Player restored. FINAL position: {playerObject.transform.position}");
            Debug.Log($"✅ Player Y: {playerObject.transform.position.y}");

            if (playerObject.transform.position.y < 0f)
            {
                Debug.LogError($"❌ Player underground! y={playerObject.transform.position.y}. Teleporting to y=10");
                Vector3 emergencyPos = playerObject.transform.position;
                emergencyPos.y = 10f;
                playerObject.transform.position = emergencyPos;
                yield return null;
                playerObject.transform.position = emergencyPos;
            }
        }
        else
        {
            Debug.LogError("❌ Player object lost during battle!");
            playerObject = GameObject.Find(playerObjectName);
            if (playerObject != null)
            {
                Debug.Log("✅ Player found again, reactivating");
                playerObject.SetActive(true);
                playerObject.transform.position = new Vector3(0, 10, 0);
            }
        }

        PartyToSpawn?.Clear();
        EnemyPartyManager.ClearParty();

        var originalScene = SceneManager.GetSceneByName(originalSceneName);
        if (originalScene.IsValid())
        {
            SceneManager.SetActiveScene(originalScene);
        }

        // RESET FLAGS (essential to not block future battles)
        isTempSceneLoaded = false;
        isBattleTransitionInProgress = false;

        Debug.Log("[TemporarySceneManager] Returned to roaming.");
    }

    // ===== HELPER METHODS =====

    /// <summary>
    /// Helper method for BattleEndState if you need to unload with IEnumerator.
    /// (Not all projects use it, but yours had it and we're keeping it.)
    /// </summary>
    /// <returns>IEnumerator for coroutine execution</returns>
    public IEnumerator UnloadBattleSceneRoutine()
    {
        Debug.Log("[TemporarySceneManager] UnloadBattleSceneRoutine started");

        if (!isTempSceneLoaded)
        {
            Debug.LogWarning("[TemporarySceneManager] No temporary scene loaded");
            // Also here: if no scene, reset transition state for safety
            isBattleTransitionInProgress = false;
            yield break;
        }

        yield return StartCoroutine(UnloadSceneRoutine());

        Debug.Log("[TemporarySceneManager] UnloadBattleSceneRoutine completed");
    }
}