// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/NewUI/BattleModeController.cs
// Version: beta 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages battle mode state by disabling non-battle UI elements during combat.
/// Disables InputSystem GameObjects and QuestHUD GameObjects when battle starts,
/// and re-enables them when battle ends. Works with runtime-spawned objects via polling.
/// </summary>
public class BattleModeController : MonoBehaviour
{
    /// <summary>Singleton instance for global access.</summary>
    public static BattleModeController Instance { get; private set; }
    // ===== CONFIGURATION =====

    [Header("Polling (per oggetti che arrivano dopo)")]
    [SerializeField] private float rescanIntervalSeconds = 0.1f; // Interval for polling inactive objects

    // ===== PRIVATE FIELDS =====

    private bool _battleMode; // Current battle mode state
    private Coroutine _routine; // Reference to the polling coroutine

    /// <summary>Set of disabled InputSystem GameObjects to re-enable later.</summary>
    private readonly HashSet<GameObject> _disabledInputGOs = new();

    /// <summary>Set of disabled QuestHUD GameObjects to re-enable later.</summary>
    private readonly HashSet<GameObject> _disabledQuestHUDs = new();

    // ===== PUBLIC PROPERTIES =====

    /// <summary>
    /// Indicates if the game is currently in battle mode.
    /// Used to block certain systems like PauseMenu during combat.
    /// </summary>
    public bool IsBattleMode => _battleMode;

    // ===== INITIALIZATION =====

    /// <summary>
    /// Initializes Singleton and makes object persistent across scenes.
    /// </summary>
    private void Awake()
    {
        // Singleton pattern implementation
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Ensures a BattleModeController instance exists in the scene.
    /// Creates one if none exists.
    /// </summary>
    /// <returns>Existing or newly created BattleModeController instance.</returns>
    public static BattleModeController EnsureExists()
    {
        if (Instance != null) return Instance;

        var go = new GameObject("BattleModeController");
        return go.AddComponent<BattleModeController>();
    }

    // ================================
    // PUBLIC API
    // ================================

    /// <summary>
    /// Enters battle mode: starts disabling InputSystem and QuestHUD objects.
    /// </summary>
    public void EnterBattleMode()
    {
        if (_battleMode) return;
        _battleMode = true;

        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(BattleModeRoutine());
    }

    /// <summary>
    /// Exits battle mode: re-enables all previously disabled objects.
    /// </summary>
    public void ExitBattleMode()
    {
        if (!_battleMode) return;
        _battleMode = false;

        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        // Re-enable InputSystem GameObjects
        foreach (var go in _disabledInputGOs)
            if (go) go.SetActive(true);
        _disabledInputGOs.Clear();

        // Re-enable QuestHUD GameObjects
        foreach (var go in _disabledQuestHUDs)
            if (go) go.SetActive(true);
        _disabledQuestHUDs.Clear();
    }

    // ================================
    // CORE BATTLE MODE ROUTINE
    // ================================

    /// <summary>
    /// Main coroutine that continuously polls for and disables non-battle UI elements.
    /// </summary>
    private IEnumerator BattleModeRoutine()
    {
        while (_battleMode)
        {
            DisableInputSystemGameObjects();
            DisableQuestHUD();

            yield return new WaitForSeconds(rescanIntervalSeconds);
        }
    }

    // ================================
    // INPUT SYSTEM HANDLING
    // ================================

    /// <summary>
    /// Finds and disables all InputSystem GameObjects in the scene.
    /// Tracks disabled objects for later re-enabling.
    /// </summary>
    private void DisableInputSystemGameObjects()
    {
        var inputs = FindObjectsByType<InputSystem>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var input in inputs)
        {
            if (!input) continue;

            var go = input.gameObject;

            if (!go.activeSelf)
            {
                _disabledInputGOs.Add(go);
                continue;
            }

            go.SetActive(false);
            _disabledInputGOs.Add(go);
        }
    }

    // ================================
    // QUEST HUD HANDLING
    // ================================

    /// <summary>
    /// Finds and disables all GameObjects named exactly "QuestHUD" in the scene.
    /// Tracks disabled objects for later re-enabling.
    /// </summary>
    private void DisableQuestHUD()
    {
        var allGOs = FindObjectsByType<GameObject>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var go in allGOs)
        {
            if (!go) continue;
            if (go.name != "QuestHUD") continue;

            if (!go.activeSelf)
            {
                _disabledQuestHUDs.Add(go);
                continue;
            }

            go.SetActive(false);
            _disabledQuestHUDs.Add(go);
        }
    }
}