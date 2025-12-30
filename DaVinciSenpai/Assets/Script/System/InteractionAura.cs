// -----------------------------------------------------------------------------------------
// File: Script/Systems/InteractionAura.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Defines an interaction detection area around the player.
/// Tracks nearby interactable and pickable objects using a trigger collider
/// and forwards them to the PriorityInteractionManager.
/// </summary>
public class InteractionAura : MonoBehaviour
{
    [Header("Debug")]
    // Enables or disables debug gizmos in the Scene view
    [SerializeField] private bool showDebugGizmos = true;

    // Color used to draw the interaction radius gizmo
    [SerializeField] private Color gizmoColor = Color.yellow;

    // Set of objects currently inside the interaction aura (no duplicates)
    private readonly HashSet<GameObject> nearbyObjects = new HashSet<GameObject>();

    // Manager responsible for handling interaction priority
    private PriorityInteractionManager priorityManager;

    // Sphere collider used as the interaction aura
    private SphereCollider auraCollider;

    private void Start()
    {
        // Find the priority interaction manager in the scene
        priorityManager = FindObjectOfType<PriorityInteractionManager>();

        // If not found, create one automatically
        if (priorityManager == null)
        {
            Debug.LogWarning("⚠️ PriorityInteractionManager not found - creating automatically");
            GameObject managerObj = new GameObject("PriorityInteractionManager");
            priorityManager = managerObj.AddComponent<PriorityInteractionManager>();
        }

        // Cache the SphereCollider used as interaction radius
        auraCollider = GetComponent<SphereCollider>();
        if (auraCollider == null)
        {
            Debug.LogError("❌ SphereCollider not found on InteractionAura!");
        }

        Debug.Log("✅ InteractionAura initialized");
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ignore objects that are not interactable or pickable
        if (!IsInteractableObject(other)) return;

        // Prevent duplicate entries
        if (nearbyObjects.Contains(other.gameObject))
        {
            Debug.LogWarning($"⚠️ {other.name} already present in aura");
            return;
        }

        // Add object to nearby set
        nearbyObjects.Add(other.gameObject);

        // Register interactable with priority manager if applicable
        IInteractable interactable = other.GetComponent<IInteractable>();
        if (interactable != null)
        {
            priorityManager?.AddInteractable(interactable);
            Debug.Log($"➕ {other.name} added to aura (Tag: {other.tag})");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Ignore objects that are not interactable or pickable
        if (!IsInteractableObject(other)) return;

        // Remove object from nearby set
        if (nearbyObjects.Remove(other.gameObject))
        {
            IInteractable interactable = other.GetComponent<IInteractable>();
            if (interactable != null)
            {
                // Remove from priority system and hide interaction UI
                priorityManager?.RemoveInteractable(interactable);
                interactable.HideUI();
                Debug.Log($"➖ {other.name} removed from aura");
            }
        }
    }

    /// <summary>
    /// Checks whether the collider belongs to a valid interactable object.
    /// </summary>
    private bool IsInteractableObject(Collider other)
    {
        return other.CompareTag("Pickable") || other.CompareTag("Interactable");
    }

    /// <summary>
    /// Returns the closest object tagged as "Interactable".
    /// </summary>
    public GameObject GetClosestInteractable()
    {
        CleanNullObjects();

        return nearbyObjects
            .Where(obj => obj != null && obj.CompareTag("Interactable"))
            .OrderBy(obj => Vector3.Distance(transform.position, obj.transform.position))
            .FirstOrDefault();
    }

    /// <summary>
    /// Returns the closest object tagged as "Pickable".
    /// </summary>
    public GameObject GetClosestPickable()
    {
        CleanNullObjects();

        return nearbyObjects
            .Where(obj => obj != null && obj.CompareTag("Pickable"))
            .OrderBy(obj => Vector3.Distance(transform.position, obj.transform.position))
            .FirstOrDefault();
    }

    /// <summary>
    /// Removes destroyed or null objects from the nearby objects set.
    /// </summary>
    private void CleanNullObjects()
    {
        nearbyObjects.RemoveWhere(obj => obj == null);
    }

    private void Update()
    {
        // Debug shortcut key
        if (Input.GetKeyDown(KeyCode.P))
        {
            DebugAuraState();
        }
    }

    /// <summary>
    /// Logs detailed information about the current state of the interaction aura.
    /// </summary>
    [ContextMenu("Debug Aura State")]
    public void DebugAuraState()
    {
        Debug.Log("=== 🎯 INTERACTION AURA DEBUG ===");
        Debug.Log($"PriorityManager active: {priorityManager != null}");
        Debug.Log($"Nearby Objects Count: {nearbyObjects.Count}");

        foreach (var obj in nearbyObjects)
        {
            if (obj == null) continue;

            IInteractable interactable = obj.GetComponent<IInteractable>();
            string name = interactable?.InteractionText ?? obj.name;
            float distance = Vector3.Distance(transform.position, obj.transform.position);

            Debug.Log($" - {name} (Tag: {obj.tag}, Distance: {distance:F2})");
        }

        // Forward debug call to priority manager
        priorityManager?.DebugInteractables();
    }

    private void OnDrawGizmos()
    {
        // Draw interaction radius in the Scene view
        if (!showDebugGizmos || auraCollider == null) return;

        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, auraCollider.radius);
    }
}
