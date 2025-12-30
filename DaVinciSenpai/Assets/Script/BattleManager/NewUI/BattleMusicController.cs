// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/NewUI/BattleMusicController.cs
// Version: beta 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Persistent singleton that manages battle music transitions.
/// Switches to battle music when combat starts and restores level music when combat ends.
/// Compatible with AudioManager.instance and supports crossfade transitions.
/// </summary>
public class BattleMusicController : MonoBehaviour
{
    /// <summary>Singleton instance for global access.</summary>
    public static BattleMusicController Instance { get; private set; }
    // ===== CONFIGURATION =====

    [Header("Battle Music")]

    /// <summary>Audio clip to play during battles.</summary>
    public AudioClip battleMusicClip;

    /// <summary>If true, uses crossfade transition between music clips.</summary>
    public bool useCrossfade = true;

    // ===== PRIVATE FIELDS =====

    /// <summary>Previous music clip to restore after battle ends.</summary>
    private AudioClip _previousClip;

    /// <summary>Flag indicating if battle music is currently playing.</summary>
    private bool _battleMusicPlaying;

    // ===== INITIALIZATION =====

    /// <summary>
    /// Initializes Singleton and makes object persistent across scenes.
    /// </summary>
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ================================
    // PUBLIC API
    // ================================

    /// <summary>
    /// Starts battle music. Call this when battle begins (e.g., in RoamingEnemy.TriggerBattle).
    /// </summary>
    public void StartBattleMusic()
    {
        if (_battleMusicPlaying) return;

        if (AudioManager.instance == null)
        {
            Debug.LogWarning("[BattleMusicController] AudioManager.instance non trovato.");
            return;
        }

        if (battleMusicClip == null)
        {
            Debug.LogWarning("[BattleMusicController] battleMusicClip non assegnato!");
            return;
        }

        // Store current music for restoration
        _previousClip = AudioManager.instance.GetCurrentMusic();

        // Play battle music
        Play(battleMusicClip);

        _battleMusicPlaying = true;

        Debug.Log($"🎵 BattleMusicController -> START battle music: {battleMusicClip.name}");
    }

    /// <summary>
    /// Restores previous level music. Call this when returning to the level after battle.
    /// </summary>
    public void RestorePreviousMusic()
    {
        if (!_battleMusicPlaying) return;

        if (AudioManager.instance == null)
        {
            Debug.LogWarning("[BattleMusicController] AudioManager.instance non trovato (restore).");
            return;
        }

        if (_previousClip != null)
        {
            Play(_previousClip);
            Debug.Log($"🎵 BattleMusicController -> RESTORE level music: {_previousClip.name}");
        }
        else
        {
            Debug.LogWarning("[BattleMusicController] previousClip era null, niente da ripristinare.");
        }

        // Reset state
        _previousClip = null;
        _battleMusicPlaying = false;
    }

    // ================================
    // PRIVATE METHODS
    // ================================

    /// <summary>
    /// Plays an audio clip using the configured transition method.
    /// </summary>
    /// <param name="clip">Audio clip to play.</param>
    private void Play(AudioClip clip)
    {
        if (clip == null) return;

        if (useCrossfade)
            AudioManager.instance.PlayMusicWithCrossfade(clip);
        else
            AudioManager.instance.PlayMusicImmediate(clip);
    }
}