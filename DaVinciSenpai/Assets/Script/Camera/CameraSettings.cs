// -----------------------------------------------------------------------------------------
// File: Script/Camera/CameraSettings.cs
// Version: betha 1.2.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// ScriptableObject configuration asset for comprehensive camera system settings.
/// Centralizes all camera-related parameters for easy tuning and consistency across scenes.
/// Supports both first-person and third-person camera modes with mode-specific configurations.
/// Enables designer-friendly camera tuning without code changes through inspector access.
/// </summary>
[CreateAssetMenu(fileName = "CameraSettings", menuName = "Custom/Camera Settings")]
public class CameraSettings : ScriptableObject
{
    [Header("Mouse Look")]
    [Tooltip("Mouse sensitivity for camera rotation - affects both X and Y axes")]
    public float mouseSensitivity = 2f;

    [Header("Vertical Clamp Angles")]
    [Tooltip("Maximum vertical angle in first-person mode (degrees) - prevents over-rotation")]
    public float firstPersonVerticalClamp = 85f;

    [Tooltip("Maximum vertical angle in third-person mode (degrees) - maintains character visibility")]
    public float thirdPersonVerticalClamp = 80f;

    [Header("Camera Transitions")]
    [Tooltip("Speed of camera position transitions between states - higher values are faster")]
    public float transitionSmoothness = 3f;

    [Header("First Person")]
    [Tooltip("Camera offset from player in first-person view - typically eye-level position")]
    public Vector3 firstPersonOffset = new Vector3(0, 1.6f, 0.1f);

    [Tooltip("Camera offset when crouching in first-person view - lowered perspective")]
    public Vector3 firstPersonCrouchOffset = new Vector3(0, 1.0f, 0.1f);

    [Header("Third Person")]
    [Tooltip("Camera offset from player in third-person view - behind and above character")]
    public Vector3 thirdPersonOffset = new Vector3(0, 1f, -2.5f);

    [Header("Third Person Collision")]
    [Tooltip("Layers with which the third-person camera should collide")]
    public LayerMask thirdPersonCollisionMask = 1;

    [Tooltip("Radius of collision sphere for third-person camera")]
    public float thirdPersonCollisionRadius = 0.3f;

    [Tooltip("Minimum distance from collision point for third-person camera")]
    public float thirdPersonCollisionOffset = 0.1f;

    [Header("First Person Collision")]
    [Tooltip("Enable/disable collision prevention in first-person mode")]
    public bool enableFirstPersonCollision = true;

    [Tooltip("Layers with which the first-person camera should collide")]
    public LayerMask firstPersonCollisionMask = 1;

    [Tooltip("Radius of collision sphere for first-person camera (smaller than third-person)")]
    public float firstPersonCollisionRadius = 0.2f;

    [Tooltip("Minimum distance from collision point for first-person camera")]
    public float firstPersonCollisionOffset = 0.15f;

    [Tooltip("Smoothness of collision adjustment in first-person mode")]
    public float firstPersonCollisionSmoothness = 15f;

    [Header("Height Constraints")]
    [Tooltip("Minimum height above ground for camera in all modes")]
    public float minimumCameraHeight = 0.8f;
}