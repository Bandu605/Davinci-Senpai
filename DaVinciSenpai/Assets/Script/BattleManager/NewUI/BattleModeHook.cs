// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/NewUI/BattleModeHook.cs
// Version: beta 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Hook component that automatically manages battle mode state based on GameObject lifecycle.
/// Attach to battle prefabs/instances to automatically enter battle mode on creation
/// and exit battle mode on destruction or disable.
/// </summary>
public class BattleModeHook : MonoBehaviour
{
    // ===== CONFIGURATION =====
    /// <summary>
    /// If true, also triggers exit battle mode when GameObject is disabled (not just destroyed).
    /// Enable this if you deactivate battle objects instead of destroying them.
    /// </summary>
    [SerializeField] private bool exitOnDisable = false;

    // ===== LIFECYCLE METHODS =====

    /// <summary>
    /// On creation: ensures BattleModeController exists and enters battle mode.
    /// </summary>
    private void Awake()
    {
        // If BattleModeController isn't in the scene, create it automatically
        BattleModeController.EnsureExists().EnterBattleMode();
    }

    /// <summary>
    /// On destruction: exits battle mode and restores normal UI.
    /// </summary>
    private void OnDestroy()
    {
        // When battle is destroyed -> restore everything
        if (BattleModeController.Instance != null)
            BattleModeController.Instance.ExitBattleMode();
    }

    /// <summary>
    /// On disable (optional): exits battle mode if configured to do so.
    /// </summary>
    private void OnDisable()
    {
        if (!exitOnDisable) return;

        if (BattleModeController.Instance != null)
            BattleModeController.Instance.ExitBattleMode();
    }
}