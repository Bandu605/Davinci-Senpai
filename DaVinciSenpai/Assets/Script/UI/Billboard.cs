// -----------------------------------------------------------------------------------------
// File: Script/UI/Billboard.cs
// Version: 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Makes a GameObject always face the camera while maintaining position relative to a target object.
/// Commonly used for UI elements, health bars, or labels that need to stay visible and properly oriented.
/// Implements smoothing options for position transitions.
/// </summary>
[DisallowMultipleComponent]
public class Billboard : MonoBehaviour
{
    [Header("Billboard Settings")]
    /// <summary>
    /// Vertical offset from the target object's position or bounds center.
    /// Positive values place the billboard above the target.
    /// </summary>
    public float verticalOffset = 0.5f;

    /// <summary>
    /// The GameObject this billboard should follow and position relative to.
    /// If null, uses the parent transform.
    /// </summary>
    public Transform targetObject;

    /// <summary>
    /// Whether to smoothly interpolate position changes.
    /// Creates a more natural movement when the target moves.
    /// </summary>
    public bool useSmoothing = true;

    /// <summary>
    /// Speed of position smoothing interpolation.
    /// Higher values make the billboard follow the target more quickly.
    /// </summary>
    public float smoothSpeed = 5f;

    /// <summary>
    /// The actual transform being tracked (targetObject or parent).
    /// </summary>
    private Transform actualTarget;

    /// <summary>
    /// Renderer component of the target for calculating bounds-based positioning.
    /// </summary>
    private Renderer actualTargetRenderer;

    /// <summary>
    /// Calculated target position for the billboard.
    /// </summary>
    private Vector3 targetPosition;

    /// <summary>
    /// Initializes target references and finds the target's renderer.
    /// Called when the GameObject starts.
    /// </summary>
    void Start()
    {
        // Determine which transform to track
        actualTarget = targetObject != null ? targetObject : transform.parent;

        // Get the renderer for bounds calculation if available
        if (actualTarget != null)
            actualTargetRenderer = actualTarget.GetComponentInChildren<Renderer>()
                                   ?? actualTarget.GetComponent<Renderer>();
    }

    /// <summary>
    /// Updates billboard position and rotation every frame after other updates.
    /// Uses LateUpdate to ensure camera movements are already processed.
    /// </summary>
    void LateUpdate()
    {
        if (Camera.main == null || actualTarget == null) return;

        UpdatePosition();
        UpdateRotation();
    }

    /// <summary>
    /// Updates the billboard's position relative to the target object.
    /// Can use either bounds center or transform position as reference.
    /// </summary>
    private void UpdatePosition()
    {
        // Calculate target position based on whether we have renderer bounds available
        if (actualTargetRenderer != null)
        {
            // Use the renderer's bounds center for more accurate positioning
            Vector3 center = actualTargetRenderer.bounds.center;
            float height = actualTargetRenderer.bounds.extents.y; // Half of the height
            targetPosition = center + Vector3.up * (height + verticalOffset);
        }
        else
        {
            // Fall back to simple transform position
            targetPosition = actualTarget.position + Vector3.up * verticalOffset;
        }

        // Apply position with optional smoothing
        if (useSmoothing)
            transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);
        else
            transform.position = targetPosition;
    }

    /// <summary>
    /// Makes the billboard always face the camera.
    /// Maintains proper up vector orientation for consistent appearance.
    /// </summary>
    private void UpdateRotation()
    {
        // Make the billboard face the same direction as the camera
        transform.LookAt(
            transform.position + Camera.main.transform.rotation * Vector3.forward,
            Camera.main.transform.rotation * Vector3.up
        );
    }

    /// <summary>
    /// Changes the target object this billboard follows.
    /// Useful for dynamically reassigning billboards at runtime.
    /// </summary>
    /// <param name="newTarget">The new transform to follow.</param>
    public void SetTarget(Transform newTarget)
    {
        targetObject = newTarget;
        actualTarget = newTarget;
        actualTargetRenderer = actualTarget.GetComponentInChildren<Renderer>()
                               ?? actualTarget.GetComponent<Renderer>();
    }

    /// <summary>
    /// Changes the vertical offset of the billboard relative to its target.
    /// </summary>
    /// <param name="offset">New vertical offset value.</param>
    public void SetVerticalOffset(float offset)
    {
        verticalOffset = offset;
    }

    /// <summary>
    /// Enables or disables position smoothing.
    /// </summary>
    /// <param name="enabled">True to enable smoothing, false for direct positioning.</param>
    public void SetSmoothingEnabled(bool enabled)
    {
        useSmoothing = enabled;
    }

    /// <summary>
    /// Sets the smoothing speed for position interpolation.
    /// </summary>
    /// <param name="speed">New smoothing speed value.</param>
    public void SetSmoothSpeed(float speed)
    {
        smoothSpeed = Mathf.Max(0.1f, speed); // Ensure positive value
    }

    /// <summary>
    /// Gets the current target transform of this billboard.
    /// </summary>
    /// <returns>The current target transform, or null if none.</returns>
    public Transform GetTarget()
    {
        return actualTarget;
    }

    /// <summary>
    /// Gets the current vertical offset value.
    /// </summary>
    /// <returns>Current vertical offset.</returns>
    public float GetVerticalOffset()
    {
        return verticalOffset;
    }

    /// <summary>
    /// Checks if the billboard is currently using smoothing.
    /// </summary>
    /// <returns>True if smoothing is enabled, false otherwise.</returns>
    public bool IsUsingSmoothing()
    {
        return useSmoothing;
    }

    /// <summary>
    /// Forces an immediate update of position and rotation without smoothing.
    /// Useful for one-time position corrections.
    /// </summary>
    public void SnapToTarget()
    {
        if (actualTarget == null) return;

        // Temporarily disable smoothing for immediate positioning
        bool wasSmoothing = useSmoothing;
        useSmoothing = false;

        UpdatePosition();
        UpdateRotation();

        // Restore original smoothing setting
        useSmoothing = wasSmoothing;
    }

    /// <summary>
    /// Refreshes the renderer reference for bounds calculation.
    /// Call this if the target's renderer changes at runtime.
    /// </summary>
    public void RefreshRendererReference()
    {
        if (actualTarget != null)
            actualTargetRenderer = actualTarget.GetComponentInChildren<Renderer>()
                                   ?? actualTarget.GetComponent<Renderer>();
    }
}