// -----------------------------------------------------------------------------------------
// File: Script/Audio/MovementAudioClips.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// ScriptableObject asset containing all audio clips for player movement and interaction sounds.
/// Centralizes audio clip management for movement systems, providing organized access to footstep
/// and action sounds categorized by movement state.
/// </summary>
/// <remarks>
/// This asset type allows audio designers to manage all movement-related sounds in one place.
/// Supports easy swapping of audio clips for different surface types or character states.
/// Includes debug information for quick verification of clip assignments.
/// </remarks>
[CreateAssetMenu(fileName = "MovementAudioClips", menuName = "Audio/Movement Audio Clips")]
public class MovementAudioClips : ScriptableObject
{
    [Header("Footstep Sounds")]
    [Tooltip("Array of audio clips for walking footsteps. Randomly selected during walk cycles.")]
    public AudioClip[] walkFootsteps;

    [Tooltip("Array of audio clips for running footsteps. Randomly selected during run cycles.")]
    public AudioClip[] runFootsteps;

    [Tooltip("Array of audio clips for crouching footsteps. Randomly selected during crouch movement.")]
    public AudioClip[] crouchFootsteps;

    [Header("Movement Action Sounds")]
    [Tooltip("Audio clip played when player jumps.")]
    public AudioClip jump;

    [Tooltip("Audio clip played when player lands from a jump or fall.")]
    public AudioClip land;

    [Tooltip("Audio clip played when player starts running (acceleration).")]
    public AudioClip startRunning;

    [Tooltip("Audio clip played when player stops running (deceleration).")]
    public AudioClip stopRunning;

    [Tooltip("Audio clip played when player starts crouching.")]
    public AudioClip startCrouching;

    [Tooltip("Audio clip played when player stops crouching (stands up).")]
    public AudioClip stopCrouching;

    [Header("Interaction Sounds")]
    [Tooltip("Audio clip played when player picks up an item.")]
    public AudioClip pickup;

    [Tooltip("Audio clip played for general interactions (talking, activating).")]
    public AudioClip interact;

    [Header("Debug Information")]
    [Tooltip("Indicates whether audio clips have been loaded into this asset.")]
    public bool isLoaded = false;

    [Tooltip("Total count of audio clips across all categories.")]
    public int totalClips = 0;

    /// <summary>
    /// Updates debug information about clip counts and loading status.
    /// Call this method after modifying clip arrays to refresh debug information.
    /// </summary>
    /// <remarks>
    /// Calculates total clip count across all arrays and updates isLoaded flag.
    /// Useful for verifying that all required clips are assigned in editor.
    /// </remarks>
    public void UpdateDebugInfo()
    {
        // Calculate total clips across all arrays
        totalClips = (walkFootsteps?.Length ?? 0) +
                    (runFootsteps?.Length ?? 0) +
                    (crouchFootsteps?.Length ?? 0);

        // Additional clips from single audio clip fields
        if (jump != null) totalClips++;
        if (land != null) totalClips++;
        if (startRunning != null) totalClips++;
        if (stopRunning != null) totalClips++;
        if (startCrouching != null) totalClips++;
        if (stopCrouching != null) totalClips++;
        if (pickup != null) totalClips++;
        if (interact != null) totalClips++;

        // Set loaded flag if any clips are assigned
        isLoaded = totalClips > 0;
    }
}