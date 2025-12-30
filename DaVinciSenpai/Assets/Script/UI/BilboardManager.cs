// -----------------------------------------------------------------------------------------
// File: Script/UI/InteractionSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the visibility of Billboard objects based on camera distance and occlusion.
/// Optimizes rendering performance by selectively enabling/disabling billboard renderers
/// when they are not visible to the player camera.
/// </summary>
public class BillboardManager : MonoBehaviour
{
    [Header("Billboard Settings")]
    /// <summary>
    /// LayerMask containing all billboard layers to be managed by this system.
    /// Used for raycasting to determine occlusion.
    /// </summary>
    [Tooltip("LayerMask con tutti i billboard da gestire")]
    public LayerMask billboardLayer;

    /// <summary>
    /// Maximum distance at which billboards remain visible.
    /// Billboards beyond this distance are automatically hidden for performance.
    /// </summary>
    [Tooltip("Distanza massima per la visibilità")]
    public float maxDistance = 50f;

    /// <summary>
    /// Reference to the main camera for visibility calculations.
    /// </summary>
    private Camera mainCamera;

    /// <summary>
    /// List of all Billboard components currently in the scene.
    /// </summary>
    private List<Billboard> billboards = new List<Billboard>();

    /// <summary>
    /// Initializes the camera reference.
    /// Called when the GameObject is first instantiated.
    /// </summary>
    void Awake()
    {
        mainCamera = Camera.main;
    }

    /// <summary>
    /// Finds and caches all Billboard components in the scene at startup.
    /// Called after Awake when the GameObject starts.
    /// </summary>
    void Start()
    {
        FindAllBillboards();
    }

    /// <summary>
    /// Updates billboard visibility every frame based on camera position and occlusion.
    /// </summary>
    void Update()
    {
        if (mainCamera == null) return;
        UpdateVisibility();
    }

    /// <summary>
    /// Finds and caches all Billboard components currently in the scene.
    /// This method scans the entire scene for Billboard objects and stores them
    /// for efficient per-frame processing.
    /// </summary>
    private void FindAllBillboards()
    {
        billboards.Clear();
        Billboard[] found = Object.FindObjectsByType<Billboard>(FindObjectsSortMode.None);
        billboards.AddRange(found);

        // Optional: Log number of billboards found for debugging
        // Debug.Log($"Found {billboards.Count} billboards in scene");
    }

    /// <summary>
    /// Updates the visibility state of all tracked billboards based on:
    /// 1. Distance from camera (culling beyond maxDistance)
    /// 2. Occlusion by other objects (raycast checking)
    /// 3. Direct line of sight to the camera
    /// </summary>
    private void UpdateVisibility()
    {
        foreach (Billboard b in billboards)
        {
            if (b == null) continue;

            // Get the renderer component for visibility control
            Renderer r = b.GetComponentInChildren<Renderer>();
            if (r == null) continue;

            // Calculate direction and distance from camera
            Vector3 dir = (r.transform.position - mainCamera.transform.position).normalized;
            float dist = Vector3.Distance(mainCamera.transform.position, r.transform.position);

            // Perform raycast to check for occlusion
            if (Physics.Raycast(mainCamera.transform.position, dir, out RaycastHit hit, maxDistance, billboardLayer))
            {
                // Check if the hit object is this billboard or its child
                bool visible = hit.collider.gameObject == r.gameObject || hit.collider.transform.IsChildOf(b.transform);

                // Enable renderer only if visible and within max distance
                r.enabled = visible && dist <= maxDistance;
            }
            else
            {
                // If raycast hits nothing or goes beyond max distance, hide the billboard
                r.enabled = false;
            }
        }
    }

    /// <summary>
    /// Adds a new Billboard to the management system at runtime.
    /// Useful for dynamically spawned billboards.
    /// </summary>
    /// <param name="billboard">The Billboard component to add.</param>
    public void AddBillboard(Billboard billboard)
    {
        if (billboard != null && !billboards.Contains(billboard))
        {
            billboards.Add(billboard);
        }
    }

    /// <summary>
    /// Removes a Billboard from the management system.
    /// Should be called when a billboard is destroyed or disabled.
    /// </summary>
    /// <param name="billboard">The Billboard component to remove.</param>
    public void RemoveBillboard(Billboard billboard)
    {
        if (billboard != null)
        {
            billboards.Remove(billboard);
        }
    }

    /// <summary>
    /// Refreshes the billboard list by finding all current Billboard components.
    /// Useful when billboards are dynamically added or removed from the scene.
    /// </summary>
    public void RefreshBillboardList()
    {
        FindAllBillboards();
    }

    /// <summary>
    /// Gets the current number of billboards being managed.
    /// </summary>
    /// <returns>Count of tracked billboards.</returns>
    public int GetBillboardCount()
    {
        return billboards.Count;
    }
}