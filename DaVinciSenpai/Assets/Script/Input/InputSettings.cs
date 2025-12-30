// -----------------------------------------------------------------------------------------
// File: Script/Input/InputSettings.cs
// Version: 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// ScriptableObject configuration asset for player input key bindings and control scheme.
/// Centralizes all input mappings for easy customization and consistency across the project.
/// Supports rebinding and configuration without code changes through inspector interface.
/// Separates input configuration from input processing logic for maintainability.
/// </summary>
/// <remarks>
/// This asset type allows designers to create multiple input configurations for different
/// control schemes (keyboard/mouse, gamepad, accessibility profiles) without modifying code.
/// All input-related scripts should reference this asset for key mappings.
/// </remarks>
[CreateAssetMenu(fileName = "InputSettings", menuName = "Input/Input Settings")]
public class InputSettings : ScriptableObject
{
    [Header("Movement Keys")]
    [Tooltip("Key used for sprint/running movement. Hold to run, release to walk.")]
    public KeyCode runKey = KeyCode.LeftShift;

    [Tooltip("Key used to toggle crouch state. Press to crouch/stand.")]
    public KeyCode crouchToggleKey = KeyCode.C;

    [Tooltip("Key used for jumping or vertical movement.")]
    public KeyCode jumpKey = KeyCode.Space;

    [Header("Interaction Keys")]
    [Tooltip("Primary interaction key for talking, picking up items, activating objects.")]
    public KeyCode interactKey = KeyCode.E;

    [Tooltip("Key to open/close the player inventory interface.")]
    public KeyCode openInventory = KeyCode.I;

    [Header("Camera Keys")]
    [Tooltip("Key to toggle between different camera views (first/third person).")]
    public KeyCode toggleViewKey = KeyCode.V;

    [Tooltip("Key to unlock/lock mouse cursor for menu navigation.")]
    public KeyCode unlockCursorKey = KeyCode.Escape;

    [Header("Mouse Settings")]
    [Tooltip("Mouse sensitivity multiplier for camera look/rotation. Higher values = faster rotation.")]
    public float mouseSensitivity = 2f;

    [Tooltip("Invert Y-axis for mouse/camera look. Check to invert up/down mouse movement.")]
    public bool invertY = false;
}