// -----------------------------------------------------------------------------------------
// File: Script/Audio/AudioDiagnosticTool.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Comprehensive diagnostic and monitoring tool for audio system troubleshooting and performance analysis.
/// Provides real-time monitoring, automated issue detection, and one-click fixes for common audio problems.
/// Features detailed reporting, performance tracking, and automated corrective actions.
/// </summary>
/// <remarks>
/// This tool helps identify audio pitch issues, performance bottlenecks, and configuration problems.
/// Includes automated monitoring, hotkey controls (F8/F9), and context menu utilities for rapid debugging.
/// </remarks>
public class AudioDiagnosticTool : MonoBehaviour
{
    [Header("Auto-Monitoring")]
    [Tooltip("Enables continuous automatic monitoring of audio system health")]
    [SerializeField] private bool enableAutoMonitoring = true;

    [Tooltip("Interval in seconds between automatic monitoring checks")]
    [SerializeField] private float monitoringInterval = 1f;

    [Header("Performance Tracking")]
    [Tooltip("Tracks frame rate performance for correlation with audio issues")]
    [SerializeField] private bool trackPerformance = true;

    /// <summary>
    /// Timer tracking last automated monitoring check
    /// </summary>
    private float lastMonitorTime;

    /// <summary>
    /// Dictionary tracking counts of audio sources by state for change detection
    /// </summary>
    private Dictionary<string, int> audioSourceCounts = new Dictionary<string, int>();

    /// <summary>
    /// Dictionary storing performance metrics for trend analysis
    /// </summary>
    private Dictionary<string, float> performanceMetrics = new Dictionary<string, float>();

    /// <summary>
    /// Baseline frame rate for performance comparison
    /// </summary>
    private float baselineFPS = 0f;

    /// <summary>
    /// Baseline delta time for performance comparison
    /// </summary>
    private float baselineDeltaTime = 0f;

    /// <summary>
    /// Frame counter for baseline calculation
    /// </summary>
    private int frameCount = 0;

    /// <summary>
    /// Main update loop handling hotkey inputs and automated monitoring
    /// </summary>
    private void Update()
    {
        // F8: Generate comprehensive diagnostic report
        if (Input.GetKeyDown(KeyCode.F8))
        {
            GenerateFullDiagnosticReport();
        }

        // F9: Quick audio system health check
        if (Input.GetKeyDown(KeyCode.F9))
        {
            QuickAudioCheck();
        }

        // Automated periodic monitoring
        if (enableAutoMonitoring)
        {
            if (Time.time - lastMonitorTime >= monitoringInterval)
            {
                MonitorAudioPerformance();
                lastMonitorTime = Time.time;
            }
        }

        // Performance tracking for baseline establishment
        if (trackPerformance)
        {
            TrackFramePerformance();
        }
    }

    /// <summary>
    /// Generates a comprehensive diagnostic report of the entire audio system
    /// </summary>
    /// <remarks>
    /// Creates a detailed multi-section report covering all aspects of audio system health.
    /// Output includes warnings, errors, and performance metrics in formatted console output.
    /// </remarks>
    private void GenerateFullDiagnosticReport()
    {
        StringBuilder report = new StringBuilder();
        report.AppendLine("╔══════════════════════════════════════════════════════════╗");
        report.AppendLine("║         🔊 AUDIO DIAGNOSTIC REPORT 🔊                   ║");
        report.AppendLine("╚══════════════════════════════════════════════════════════╝");
        report.AppendLine();
        report.AppendLine("═══ 1. AUDIO SOURCES ═══");
        CheckAllAudioSources(report);
        report.AppendLine();
        report.AppendLine("═══ 2. AUDIO LISTENER ═══");
        CheckAudioListener(report);
        report.AppendLine();
        report.AppendLine("═══ 3. AUDIO SETTINGS ═══");
        CheckAudioSettings(report);
        report.AppendLine();
        report.AppendLine("═══ 4. PLAYER AUDIO SYSTEM ═══");
        CheckPlayerAudioSystem(report);
        report.AppendLine();
        report.AppendLine("═══ 5. PERFORMANCE METRICS ═══");
        CheckPerformance(report);
        report.AppendLine();
        report.AppendLine("═══ 6. MOVEMENT SYSTEM ═══");
        CheckMovementSystem(report);
        report.AppendLine();
        report.AppendLine("═══ 7. TIME & PHYSICS ═══");
        CheckTimeAndPhysics(report);
        report.AppendLine();
        report.AppendLine("═══ 8. ACTIVE COROUTINES & UPDATES ═══");
        CheckActiveCoroutines(report);
        report.AppendLine();
        Debug.Log(report.ToString());
    }

    /// <summary>
    /// Analyzes all AudioSource components in the scene
    /// </summary>
    /// <param name="report">StringBuilder to append diagnostic information</param>
    /// <remarks>
    /// Checks for common AudioSource issues including pitch deviations, missing clips,
    /// and improper volume settings while playing.
    /// </remarks>
    private void CheckAllAudioSources(StringBuilder report)
    {
        AudioSource[] allSources = FindObjectsOfType<AudioSource>();
        report.AppendLine($"Total AudioSources in scene: {allSources.Length}");

        int playingCount = 0;
        int pausedCount = 0;
        int stoppedCount = 0;
        int pitchIssues = 0;

        foreach (var source in allSources)
        {
            if (source.isPlaying) playingCount++;
            else if (source.time > 0) pausedCount++;
            else stoppedCount++;

            // Detect pitch deviations from standard 1.0
            if (Mathf.Abs(source.pitch - 1.0f) > 0.01f)
            {
                pitchIssues++;
                report.AppendLine($"⚠️ WARNING: {source.gameObject.name} has pitch = {source.pitch} (should be 1.0)");
            }

            // Detect playing sources without assigned audio clips
            if (source.isPlaying && source.clip == null)
            {
                report.AppendLine($"❌ ERROR: {source.gameObject.name} is playing but has no clip!");
            }

            // Detect near-silent playing sources
            if (source.volume <= 0.01f && source.isPlaying)
            {
                report.AppendLine($"⚠️ WARNING: {source.gameObject.name} is playing but volume is {source.volume}");
            }
        }

        report.AppendLine($"  Playing: {playingCount}");
        report.AppendLine($"  Paused: {pausedCount}");
        report.AppendLine($"  Stopped: {stoppedCount}");
        report.AppendLine($"  Pitch Issues: {pitchIssues}");
    }

    /// <summary>
    /// Checks AudioListener configuration and count
    /// </summary>
    /// <param name="report">StringBuilder to append diagnostic information</param>
    /// <remarks>
    /// Validates that exactly one AudioListener exists in the scene as required by Unity.
    /// Multiple or missing listeners cause audio rendering issues.
    /// </remarks>
    private void CheckAudioListener(StringBuilder report)
    {
        AudioListener[] listeners = FindObjectsOfType<AudioListener>();
        if (listeners.Length == 0)
        {
            report.AppendLine("❌ CRITICAL: No AudioListener found in scene!");
        }
        else if (listeners.Length > 1)
        {
            report.AppendLine($"⚠️ WARNING: Multiple AudioListeners found ({listeners.Length})!");
            foreach (var listener in listeners)
            {
                report.AppendLine($"  - {listener.gameObject.name}");
            }
        }
        else
        {
            report.AppendLine($"✅ AudioListener: {listeners[0].gameObject.name}");
        }
    }

    /// <summary>
    /// Checks Unity AudioSettings configuration
    /// </summary>
    /// <param name="report">StringBuilder to append diagnostic information</param>
    /// <remarks>
    /// Reports technical audio settings that affect performance and latency.
    /// Warns about potentially problematic configurations like large DSP buffer sizes.
    /// </remarks>
    private void CheckAudioSettings(StringBuilder report)
    {
        var config = AudioSettings.GetConfiguration();
        report.AppendLine($"Sample Rate: {config.sampleRate} Hz");
        report.AppendLine($"DSP Buffer Size: {config.dspBufferSize}");
        report.AppendLine($"Num Real Voices: {config.numRealVoices}");
        report.AppendLine($"Num Virtual Voices: {config.numVirtualVoices}");
        report.AppendLine($"Speaker Mode: {config.speakerMode}");

        if (config.dspBufferSize > 1024)
        {
            report.AppendLine($"⚠️ WARNING: DSP Buffer is large ({config.dspBufferSize}), may cause latency");
        }

        report.AppendLine($"Global Volume: {AudioListener.volume}");

        if (AudioListener.pause)
        {
            report.AppendLine("❌ CRITICAL: AudioListener is PAUSED!");
        }
    }

    /// <summary>
    /// Analyzes PlayerAudioSystem component state
    /// </summary>
    /// <param name="report">StringBuilder to append diagnostic information</param>
    /// <remarks>
    /// Uses reflection to access private fields of PlayerAudioSystem for detailed inspection.
    /// Checks footsteps and action audio sources for proper configuration and playback.
    /// </remarks>
    private void CheckPlayerAudioSystem(StringBuilder report)
    {
        PlayerAudioSystem audioSystem = FindObjectOfType<PlayerAudioSystem>();
        if (audioSystem == null)
        {
            report.AppendLine("❌ PlayerAudioSystem not found!");
            return;
        }

        report.AppendLine($"✅ PlayerAudioSystem found: {audioSystem.gameObject.name}");

        // Use reflection to access private fields safely
        System.Type audioType = audioSystem.GetType();
        var footstepsField = audioType.GetField("footstepsSource",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var actionsField = audioType.GetField("actionsSource",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (footstepsField != null)
        {
            AudioSource footsteps = footstepsField.GetValue(audioSystem) as AudioSource;
            if (footsteps != null)
            {
                report.AppendLine($"  Footsteps Source:");
                report.AppendLine($"    - Is Playing: {footsteps.isPlaying}");
                report.AppendLine($"    - Pitch: {footsteps.pitch}");
                report.AppendLine($"    - Volume: {footsteps.volume}");
                report.AppendLine($"    - Time: {footsteps.time}");

                if (Mathf.Abs(footsteps.pitch - 1.0f) > 0.01f)
                {
                    report.AppendLine($"    ⚠️ WARNING: Pitch is {footsteps.pitch} instead of 1.0!");
                }
            }
        }

        if (actionsField != null)
        {
            AudioSource actions = actionsField.GetValue(audioSystem) as AudioSource;
            if (actions != null)
            {
                report.AppendLine($"  Actions Source:");
                report.AppendLine($"    - Is Playing: {actions.isPlaying}");
                report.AppendLine($"    - Pitch: {actions.pitch}");
                report.AppendLine($"    - Volume: {actions.volume}");

                if (Mathf.Abs(actions.pitch - 1.0f) > 0.01f)
                {
                    report.AppendLine($"    ⚠️ WARNING: Pitch is {actions.pitch} instead of 1.0!");
                }
            }
        }
    }

    /// <summary>
    /// Analyzes performance metrics and frame timing
    /// </summary>
    /// <param name="report">StringBuilder to append diagnostic information</param>
    /// <remarks>
    /// Tracks FPS, delta time, memory usage, and compares against baseline performance.
    /// Detects significant performance drops and frame time budget violations.
    /// </remarks>
    private void CheckPerformance(StringBuilder report)
    {
        float currentFPS = 1.0f / Time.smoothDeltaTime;
        float currentDeltaTime = Time.deltaTime * 1000f; // Convert to milliseconds

        report.AppendLine($"Current FPS: {currentFPS:F1}");
        report.AppendLine($"Delta Time: {currentDeltaTime:F2}ms");
        report.AppendLine($"Time Scale: {Time.timeScale}");
        report.AppendLine($"Fixed Delta Time: {Time.fixedDeltaTime * 1000f:F2}ms");

        // Compare against baseline if established
        if (baselineFPS > 0)
        {
            float fpsChange = ((currentFPS - baselineFPS) / baselineFPS) * 100f;
            report.AppendLine($"FPS Change from baseline: {fpsChange:F1}%");

            if (fpsChange < -20f)
            {
                report.AppendLine("⚠️ WARNING: Significant FPS drop detected!");
            }
        }

        // Check frame time budget (60fps = 16.66ms per frame)
        if (currentDeltaTime > 16.66f)
        {
            report.AppendLine($"⚠️ WARNING: Frame time exceeds 60fps budget ({currentDeltaTime:F2}ms > 16.66ms)");
        }

        // Check managed memory usage
        long totalMemory = System.GC.GetTotalMemory(false) / (1024 * 1024); // Convert to MB
        report.AppendLine($"Managed Memory: {totalMemory} MB");
    }

    /// <summary>
    /// Checks MovementSystem state for audio correlation
    /// </summary>
    /// <param name="report">StringBuilder to append diagnostic information</param>
    /// <remarks>
    /// Movement state often correlates with audio issues (footsteps, environmental sounds).
    /// Reports player movement state for debugging movement-related audio problems.
    /// </remarks>
    private void CheckMovementSystem(StringBuilder report)
    {
        MovementSystem movement = FindObjectOfType<MovementSystem>();
        if (movement == null)
        {
            report.AppendLine("❌ MovementSystem not found!");
            return;
        }

        report.AppendLine($"✅ MovementSystem found");
        report.AppendLine($"  Is Moving: {movement.IsMoving}");
        report.AppendLine($"  Is Running: {movement.IsRunning}");
        report.AppendLine($"  Is Crouching: {movement.IsCrouching}");
        report.AppendLine($"  Is Grounded: {movement.IsGrounded}");
        report.AppendLine($"  Is Externally Locked: {movement.IsExternallyLocked}");
        report.AppendLine($"  Velocity: {movement.Velocity}");
    }

    /// <summary>
    /// Checks time and physics settings affecting audio playback
    /// </summary>
    /// <param name="report">StringBuilder to append diagnostic information</param>
    /// <remarks>
    /// Time scale deviations can cause audio pitch and timing issues.
    /// Reports Unity time and physics settings that influence audio behavior.
    /// </remarks>
    private void CheckTimeAndPhysics(StringBuilder report)
    {
        report.AppendLine($"Time.timeScale: {Time.timeScale}");
        report.AppendLine($"Time.fixedDeltaTime: {Time.fixedDeltaTime}");
        report.AppendLine($"Time.maximumDeltaTime: {Time.maximumDeltaTime}");
        report.AppendLine($"Physics.autoSimulation: {Physics.autoSimulation}");

        if (Mathf.Abs(Time.timeScale - 1.0f) > 0.01f)
        {
            report.AppendLine($"⚠️ WARNING: Time scale is {Time.timeScale} (not 1.0)!");
        }
    }

    /// <summary>
    /// Checks active scripts and game objects for performance context
    /// </summary>
    /// <param name="report">StringBuilder to append diagnostic information</param>
    /// <remarks>
    /// Provides context on scene complexity which can affect audio performance.
    /// Counts active behaviors and total game objects for performance correlation.
    /// </remarks>
    private void CheckActiveCoroutines(StringBuilder report)
    {
        MonoBehaviour[] allBehaviours = FindObjectsOfType<MonoBehaviour>();
        int activeScripts = 0;

        foreach (var behaviour in allBehaviours)
        {
            if (behaviour.enabled && behaviour.gameObject.activeInHierarchy)
            {
                activeScripts++;
            }
        }

        report.AppendLine($"Active MonoBehaviours: {activeScripts}");
        report.AppendLine($"Total GameObjects: {FindObjectsOfType<GameObject>().Length}");
    }

    /// <summary>
    /// Performs a quick health check of the audio system
    /// </summary>
    /// <remarks>
    /// Provides concise summary of critical audio issues without full report overhead.
    /// Useful for rapid debugging during development.
    /// </remarks>
    private void QuickAudioCheck()
    {
        Debug.Log("=== 🔊 QUICK AUDIO CHECK ===");

        AudioSource[] sources = FindObjectsOfType<AudioSource>();
        bool foundIssue = false;
        int pitchIssues = 0;

        // Check for pitch deviations
        foreach (var source in sources)
        {
            if (Mathf.Abs(source.pitch - 1.0f) > 0.01f && source.isPlaying)
            {
                Debug.LogWarning($"⚠️ {source.gameObject.name} has pitch = {source.pitch}");
                foundIssue = true;
                pitchIssues++;
            }
        }

        // Check time scale
        if (Mathf.Abs(Time.timeScale - 1.0f) > 0.01f)
        {
            Debug.LogWarning($"⚠️ Time.timeScale = {Time.timeScale}");
            foundIssue = true;
        }

        // Check AudioListener count
        AudioListener[] listeners = FindObjectsOfType<AudioListener>();
        if (listeners.Length != 1)
        {
            Debug.LogWarning($"⚠️ Found {listeners.Length} AudioListeners (should be 1)");
            foundIssue = true;
        }

        if (!foundIssue)
        {
            Debug.Log("✅ No obvious audio issues detected");
        }
        else
        {
            Debug.Log($"🎵 Found {pitchIssues} pitch issues");
        }

        // Report current performance
        float fps = 1.0f / Time.smoothDeltaTime;
        Debug.Log($"Current FPS: {fps:F1}, TimeScale: {Time.timeScale}");
    }

    /// <summary>
    /// Automatically monitors audio performance and detects issues
    /// </summary>
    /// <remarks>
    /// Runs at configured intervals to detect pitch drift and sudden changes in audio source count.
    /// Logs warnings when issues are detected for proactive debugging.
    /// </remarks>
    private void MonitorAudioPerformance()
    {
        AudioSource[] sources = FindObjectsOfType<AudioSource>();
        int playingCount = 0;
        int pitchIssues = 0;

        // Count playing sources and detect pitch issues
        foreach (var source in sources)
        {
            if (source.isPlaying)
            {
                playingCount++;
                if (Mathf.Abs(source.pitch - 1.0f) > 0.01f)
                {
                    pitchIssues++;
                    Debug.LogWarning($"⚠️ [AUTO] Pitch drift detected on {source.gameObject.name}: {source.pitch}");
                }
            }
        }

        // Detect sudden changes in audio source count
        if (audioSourceCounts.ContainsKey("playing"))
        {
            int previousPlaying = audioSourceCounts["playing"];
            if (Mathf.Abs(playingCount - previousPlaying) > 5)
            {
                Debug.LogWarning($"⚠️ [AUTO] Sudden change in playing audio sources: {previousPlaying} -> {playingCount}");
            }
        }

        audioSourceCounts["playing"] = playingCount;

        // Report pitch issues
        if (pitchIssues > 0)
        {
            Debug.LogWarning($"⚠️ [AUTO] Found {pitchIssues} audio sources with pitch issues");
        }
    }

    /// <summary>
    /// Tracks frame performance to establish baseline metrics
    /// </summary>
    /// <remarks>
    /// Establishes performance baseline after 60 frames for future comparison.
    /// Helps detect performance degradation correlated with audio issues.
    /// </remarks>
    private void TrackFramePerformance()
    {
        frameCount++;
        if (frameCount == 60) // After 60 frames, set baseline
        {
            baselineFPS = 1.0f / Time.smoothDeltaTime;
            baselineDeltaTime = Time.deltaTime;
            Debug.Log($"📊 Performance baseline set: {baselineFPS:F1} FPS");
        }
    }

    /// <summary>
    /// ContextMenu method to fix all audio pitch issues and system settings
    /// </summary>
    /// <remarks>
    /// One-click fix for common audio problems:
    /// - Resets all AudioSource pitches to 1.0
    /// - Normalizes time scale to 1.0
    /// - Unpauses AudioListener if paused
    /// </remarks>
    [ContextMenu("Fix Audio Pitch Issues")]
    public void FixAllAudioPitchIssues()
    {
        Debug.Log("🎵 Fixing all audio pitch issues...");

        int fixedCount = 0;
        AudioSource[] allSources = FindObjectsOfType<AudioSource>();

        // Fix pitch deviations
        foreach (var source in allSources)
        {
            if (Mathf.Abs(source.pitch - 1.0f) > 0.01f)
            {
                float oldPitch = source.pitch;
                source.pitch = 1.0f;
                Debug.Log($"✅ Fixed {source.gameObject.name}: {oldPitch} -> 1.0");
                fixedCount++;
            }
        }

        // Force TimeScale to normal
        if (Mathf.Abs(Time.timeScale - 1.0f) > 0.01f)
        {
            Debug.Log($"✅ Fixed Time.timeScale: {Time.timeScale} -> 1.0");
            Time.timeScale = 1.0f;
        }

        // Ensure AudioListener is not paused
        if (AudioListener.pause)
        {
            Debug.Log("✅ Unpaused AudioListener");
            AudioListener.pause = false;
        }

        Debug.Log($"🎵 Fixed {fixedCount} audio sources and system settings");
    }

    /// <summary>
    /// ContextMenu method to manually generate full diagnostic report
    /// </summary>
    [ContextMenu("Generate Full Report")]
    public void ManualFullReport()
    {
        GenerateFullDiagnosticReport();
    }

    /// <summary>
    /// ContextMenu method to reset performance baseline
    /// </summary>
    [ContextMenu("Reset Baseline")]
    public void ResetBaseline()
    {
        baselineFPS = 0f;
        baselineDeltaTime = 0f;
        frameCount = 0;
        Debug.Log("📊 Performance baseline reset");
    }

    /// <summary>
    /// ContextMenu method to fix common audio issues automatically
    /// </summary>
    /// <remarks>
    /// Aggressively fixes multiple common audio problems:
    /// - Pitch deviations
    /// - Time scale issues
    /// - Multiple AudioListeners
    /// </remarks>
    [ContextMenu("Fix Common Issues")]
    public void TryFixCommonIssues()
    {
        Debug.Log("🔧 Attempting to fix common audio issues...");
        int fixCount = 0;

        AudioSource[] sources = FindObjectsOfType<AudioSource>();

        // Fix pitch issues
        foreach (var source in sources)
        {
            if (Mathf.Abs(source.pitch - 1.0f) > 0.01f)
            {
                source.pitch = 1.0f;
                Debug.Log($"✅ Fixed pitch on {source.gameObject.name}");
                fixCount++;
            }
        }

        // Fix time scale
        if (Mathf.Abs(Time.timeScale - 1.0f) > 0.01f)
        {
            Time.timeScale = 1.0f;
            Debug.Log("✅ Fixed Time.timeScale");
            fixCount++;
        }

        // Fix multiple AudioListeners
        AudioListener[] listeners = FindObjectsOfType<AudioListener>();
        if (listeners.Length > 1)
        {
            for (int i = 1; i < listeners.Length; i++)
            {
                listeners[i].enabled = false;
                Debug.Log($"✅ Disabled extra AudioListener on {listeners[i].gameObject.name}");
                fixCount++;
            }
        }

        Debug.Log($"🔧 Fixed {fixCount} issues");
    }
}