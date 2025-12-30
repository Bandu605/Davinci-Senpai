// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/TowerManager.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Central manager responsible for tracking all HarmonicTowers in the scene.
/// Responsibilities:
/// - Finds and stores references to all HarmonicTower instances
/// - Subscribes to tower events and tracks progression (fixed count / completion state)
/// - Triggers global SFX for:
///   - Single tower fixed
///   - Milestone progress (25/50/75%)
///   - All towers fixed completion
/// - Exposes query methods for UI, quest logic, debugging and progression evaluation
/// </summary>
public class TowerManager : MonoBehaviour
{
    // -----------------------------
    // Configuration
    // -----------------------------

    [Header("Tower Configuration")]
    [SerializeField] private List<HarmonicTower> allTowers = new List<HarmonicTower>();
    // NOTE: If manually assigned in Inspector, FindAllTowers() currently adds scene towers on top
    // (potentially creating duplicates). Consider clearing or de-duplicating if needed.

    // -----------------------------
    // Audio Settings
    // -----------------------------

    [Header("Audio Settings")]
    [SerializeField] private AudioClip towerFixedSound;          // SFX played every time a tower becomes fixed
    [SerializeField] private AudioClip allTowersFixedSound;      // SFX played when the last tower is fixed (completion)
    [SerializeField] private AudioClip progressMilestoneSound;   // SFX played on milestone progress thresholds
    [SerializeField] private float managerVolume = 1.0f;         // Master volume multiplier for manager-level SFX

    // -----------------------------
    // Runtime State
    // -----------------------------

    private int fixedTowersCount = 0;        // How many towers are currently fixed (tracked via events)
    private bool allTowersFixed = false;     // True once the full completion condition is reached (prevents double firing)
    private AudioSource managerAudioSource;  // 2D AudioSource (global) - mainly reserved / optional

    /// <summary>
    /// Fired whenever a tower is fixed, passing the current fixed count.
    /// Useful for UI updates or quest progression.
    /// </summary>
    public System.Action<int> OnTowerFixed;

    /// <summary>
    /// Fired once when all towers are fixed.
    /// </summary>
    public System.Action OnAllTowersFixed;

    // -----------------------------
    // Unity Lifecycle
    // -----------------------------

    /// <summary>
    /// Initializes audio, discovers towers in the scene, subscribes to events.
    /// </summary>
    private void Start()
    {
        InitializeAudio();
        FindAllTowers();
        SetupTowerEvents();

        Debug.Log($"🗼 TowerManager initialized with {allTowers.Count} towers");
    }

    /// <summary>
    /// Creates and configures a 2D AudioSource for global sounds (non-spatial).
    /// NOTE: In this implementation playback is delegated to AudioManager, but this AudioSource
    /// can be used in the future for manager-driven audio logic.
    /// </summary>
    private void InitializeAudio()
    {
        managerAudioSource = gameObject.AddComponent<AudioSource>();
        managerAudioSource.playOnAwake = false;
        managerAudioSource.loop = false;
        managerAudioSource.spatialBlend = 0f; // 2D (global) audio

        Debug.Log("🔊 TowerManager AudioSource initialized");
    }

    /// <summary>
    /// Finds all HarmonicTower components in the active scene and stores them.
    /// NOTE:
    /// - This uses FindObjectsOfType which can be expensive and should be done sparingly (Start is OK).
    /// - It currently appends to allTowers; if towers are already assigned via Inspector, duplicates may occur.
    /// </summary>
    private void FindAllTowers()
    {
        HarmonicTower[] foundTowers = FindObjectsOfType<HarmonicTower>();
        allTowers.AddRange(foundTowers);

        Debug.Log($"🗼 Found {allTowers.Count} Harmonic Towers in scene");
    }

    /// <summary>
    /// Subscribes the manager handler to each tower OnTowerFixed event.
    /// </summary>
    private void SetupTowerEvents()
    {
        foreach (var tower in allTowers)
        {
            tower.OnTowerFixed += OnTowerFixedHandler;
        }
    }

    // -----------------------------
    // Event Handling / Progression
    // -----------------------------

    /// <summary>
    /// Handles the event raised by an individual tower when it becomes fixed.
    /// Updates counters, plays sounds, checks milestones and completion.
    /// </summary>
    private void OnTowerFixedHandler(HarmonicTower tower)
    {
        // Safety guard: ensure we only count towers that report a fixed state.
        // (Event could theoretically be fired during transitions or forced changes.)
        if (tower.IsFixed)
        {
            fixedTowersCount++;
            Debug.Log($"🗼 Tower fixed! Total: {fixedTowersCount}/{allTowers.Count}");

            // Play the "tower fixed" feedback sound (manager-level).
            PlayTowerFixedSound();

            // Check if we reached a progress milestone (25/50/75%).
            CheckProgressMilestones();

            // Completion condition: last tower fixed (and completion not already processed).
            if (fixedTowersCount >= allTowers.Count && !allTowersFixed)
            {
                allTowersFixed = true;

                // Notify completion listeners.
                OnAllTowersFixed?.Invoke();

                // Play completion SFX (and additional celebratory sounds).
                PlayAllTowersFixedSound();

                Debug.Log("🎉 ALL TOWERS FIXED! World harmony restored!");
            }

            // Notify listeners about the updated fixed count.
            OnTowerFixed?.Invoke(fixedTowersCount);
        }
    }

    // -----------------------------
    // Audio Playback (Manager-level)
    // -----------------------------

    /// <summary>
    /// Plays the manager SFX for a single tower fixed.
    /// Uses clip if assigned, otherwise uses AudioManager string fallback.
    /// </summary>
    private void PlayTowerFixedSound()
    {
        if (towerFixedSound != null)
        {
            AudioManager.instance.PlaySFX(towerFixedSound, managerVolume);
            Debug.Log($"🔊 Playing tower fixed sound: {towerFixedSound.name}");
        }
        else
        {
            // Fallback ID expected to exist in AudioManager database.
            AudioManager.instance.PlaySFX("tower_fixed");
        }
    }

    /// <summary>
    /// Plays the manager SFX when all towers are fixed.
    /// Also triggers optional victory/ambient sounds for a stronger completion effect.
    /// </summary>
    private void PlayAllTowersFixedSound()
    {
        if (allTowersFixedSound != null)
        {
            // Slightly boosted volume for final completion.
            AudioManager.instance.PlaySFX(allTowersFixedSound, managerVolume * 1.2f);
            Debug.Log($"🔊 Playing all towers fixed sound: {allTowersFixedSound.name}");
        }
        else
        {
            AudioManager.instance.PlaySFX("all_towers_fixed");
        }

        // Optional extra celebratory and environmental SFX (expects IDs in AudioManager).
        AudioManager.instance.PlaySFX("victory_music");
        AudioManager.instance.PlaySFX("environment_harmony");
    }

    /// <summary>
    /// Checks for milestone thresholds (25%, 50%, 75%) and triggers milestone sound once per threshold.
    /// Uses a count-based equality check to avoid re-triggering the same milestone multiple times.
    /// </summary>
    private void CheckProgressMilestones()
    {
        float progress = (float)fixedTowersCount / allTowers.Count;

        // Milestone sounds:
        // - The "progress >= X" ensures we passed the threshold
        // - The "fixedTowersCount == CeilToInt(total * X)" ensures we trigger exactly on that tower count
        if (progress >= 0.25f && fixedTowersCount == Mathf.CeilToInt(allTowers.Count * 0.25f))
        {
            PlayProgressMilestoneSound("25% completed");
        }
        else if (progress >= 0.5f && fixedTowersCount == Mathf.CeilToInt(allTowers.Count * 0.5f))
        {
            PlayProgressMilestoneSound("50% completed");
        }
        else if (progress >= 0.75f && fixedTowersCount == Mathf.CeilToInt(allTowers.Count * 0.75f))
        {
            PlayProgressMilestoneSound("75% completed");
        }
    }

    /// <summary>
    /// Plays milestone sound and logs the milestone text.
    /// Uses clip if assigned, otherwise uses AudioManager string fallback.
    /// </summary>
    private void PlayProgressMilestoneSound(string milestoneText)
    {
        if (progressMilestoneSound != null)
        {
            AudioManager.instance.PlaySFX(progressMilestoneSound, managerVolume * 0.8f);
        }
        else
        {
            AudioManager.instance.PlaySFX("progress_milestone");
        }

        Debug.Log($"🎯 Progress milestone: {milestoneText}");
    }

    // -----------------------------
    // Public Query API
    // -----------------------------

    /// <summary>
    /// Returns a copy of the full tower list to preserve encapsulation.
    /// </summary>
    public List<HarmonicTower> GetAllTowers()
    {
        return new List<HarmonicTower>(allTowers);
    }

    /// <summary>
    /// Returns all towers currently fixed.
    /// </summary>
    public List<HarmonicTower> GetFixedTowers()
    {
        return allTowers.Where(t => t.IsFixed).ToList();
    }

    /// <summary>
    /// Returns all towers not yet fixed.
    /// </summary>
    public List<HarmonicTower> GetRemainingTowers()
    {
        return allTowers.Where(t => !t.IsFixed).ToList();
    }

    /// <summary>
    /// Returns current fixed count tracked by the manager.
    /// </summary>
    public int GetFixedTowersCount()
    {
        return fixedTowersCount;
    }

    /// <summary>
    /// Returns total tower count known by the manager.
    /// </summary>
    public int GetTotalTowersCount()
    {
        return allTowers.Count;
    }

    /// <summary>
    /// Returns completion progress in [0..1]. Returns 0 if there are no towers.
    /// </summary>
    public float GetProgressPercentage()
    {
        return allTowers.Count > 0 ? (float)fixedTowersCount / allTowers.Count : 0f;
    }

    /// <summary>
    /// True if all towers have been fixed (completion reached and processed).
    /// </summary>
    public bool AreAllTowersFixed()
    {
        return allTowersFixed;
    }

    // -----------------------------
    // Editor / Debug Utilities
    // -----------------------------

    /// <summary>
    /// Editor context menu: force-fixes all towers that are not fixed yet.
    /// Useful for testing late-game events and quest completion.
    /// </summary>
    [ContextMenu("Force Fix All Towers")]
    public void ForceFixAllTowers()
    {
        Debug.Log("⚡ Force fixing all towers...");

        foreach (var tower in allTowers)
        {
            if (!tower.IsFixed)
            {
                tower.ForceFixTower();
            }
        }

        // Debug sound for forced completion.
        AudioManager.instance.PlaySFX("debug_complete");
    }

    /// <summary>
    /// Editor context menu: plays the single tower fixed sound.
    /// </summary>
    [ContextMenu("Test Tower Fixed Sound")]
    public void TestTowerFixedSound()
    {
        PlayTowerFixedSound();
    }

    /// <summary>
    /// Editor context menu: plays the "all towers fixed" completion sound.
    /// </summary>
    [ContextMenu("Test All Towers Fixed Sound")]
    public void TestAllTowersFixedSound()
    {
        PlayAllTowersFixedSound();
    }

    /// <summary>
    /// Editor context menu: plays the milestone sound for testing.
    /// </summary>
    [ContextMenu("Test Progress Milestone Sound")]
    public void TestProgressMilestoneSound()
    {
        PlayProgressMilestoneSound("Test milestone");
    }

    /// <summary>
    /// Editor context menu: resets all towers and manager internal state.
    /// Uses reflection to call ResetTower() if present (supports derived implementations).
    /// </summary>
    [ContextMenu("Reset All Towers")]
    public void ResetAllTowers()
    {
        Debug.Log("🔄 Resetting all towers...");

        foreach (var tower in allTowers)
        {
            // Reflection allows derived classes to override/define ResetTower even if not accessible directly.
            var resetMethod = tower.GetType().GetMethod("ResetTower");
            if (resetMethod != null)
            {
                resetMethod.Invoke(tower, null);
            }
        }

        // Reset manager internal counters.
        fixedTowersCount = 0;
        allTowersFixed = false;

        // Global reset feedback SFX.
        AudioManager.instance.PlaySFX("system_reset");

        Debug.Log("✅ All towers reset");
    }

    /// <summary>
    /// Editor context menu: prints a readable list of tower states and a quick progress summary.
    /// Attempts to infer tower type by checking for known components (BallTower/LeverTower/CodeTower).
    /// </summary>
    [ContextMenu("Debug Tower States")]
    public void DebugTowerStates()
    {
        Debug.Log("=== 🗼 TOWER STATES ===");

        foreach (var tower in allTowers)
        {
            // Basic type inference for debug output only.
            string type = "Unknown";
            if (tower.GetComponent<BallTower>() != null) type = "Ball";
            else if (tower.GetComponent<LeverTower>() != null) type = "Lever";
            else if (tower.GetComponent<CodeTower>() != null) type = "Code";

            Debug.Log($"🗼 {tower.name} ({type}): {(tower.IsFixed ? "✅ FIXED" : "❌ BROKEN")}");
        }

        Debug.Log($"📊 Progress: {fixedTowersCount}/{allTowers.Count} ({GetProgressPercentage():P0})");
    }

    /// <summary>
    /// Editor context menu: logs the manager audio configuration and AudioManager availability.
    /// Useful to diagnose missing references or database IDs.
    /// </summary>
    [ContextMenu("Debug Audio Status")]
    public void DebugAudioStatus()
    {
        Debug.Log("=== 🔊 TOWER MANAGER AUDIO STATUS ===");
        Debug.Log($"Tower Fixed Sound: {towerFixedSound?.name ?? "None"}");
        Debug.Log($"All Towers Sound: {allTowersFixedSound?.name ?? "None"}");
        Debug.Log($"Progress Sound: {progressMilestoneSound?.name ?? "None"}");
        Debug.Log($"Volume: {managerVolume}");
        Debug.Log($"AudioManager Available: {AudioManager.instance != null}");
    }

    // -----------------------------
    // Cleanup
    // -----------------------------

    /// <summary>
    /// Unsubscribes from all tower events to avoid memory leaks and dangling delegates.
    /// </summary>
    private void OnDestroy()
    {
        foreach (var tower in allTowers)
        {
            if (tower != null)
            {
                tower.OnTowerFixed -= OnTowerFixedHandler;
            }
        }

        Debug.Log("🔇 TowerManager destroyed and cleaned up");
    }

    // -----------------------------
    // Optional: Dynamic Music
    // -----------------------------

    /// <summary>
    /// Optional helper: updates background music based on global progress.
    /// Intended to be called when progress changes (e.g., from OnTowerFixedHandler)
    /// or periodically by an external music controller.
    /// </summary>
    public void UpdateBackgroundMusic()
    {
        float progress = GetProgressPercentage();

        // Change music according to progression thresholds.
        if (progress >= 0.75f)
        {
            AudioManager.instance.PlaySFX("music_final_stage");
        }
        else if (progress >= 0.5f)
        {
            AudioManager.instance.PlaySFX("music_mid_stage");
        }
        else if (progress >= 0.25f)
        {
            AudioManager.instance.PlaySFX("music_early_stage");
        }
    }
}
