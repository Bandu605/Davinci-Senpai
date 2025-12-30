// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/PriorityInteractionManager.cs
// Version: betha 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class PriorityInteractionManager : MonoBehaviour
{
    [System.Serializable]
    public class InteractablePriority
    {
        public IInteractable interactable;
        public int priority;
        public float distance;
        public GameObject gameObject;

        public bool IsValid()
        {
            if (interactable == null || gameObject == null)
                return false;

            // Verifica che il MonoBehaviour sia ancora valido
            MonoBehaviour mono = interactable as MonoBehaviour;
            return mono != null && mono.gameObject != null;
        }
    }

    private List<InteractablePriority> nearbyInteractables = new List<InteractablePriority>();
    private IInteractable currentInteractable;
    private Transform playerTransform;

    private bool isProcessingInteraction = false;
    private float interactionCooldown = 0.5f;
    private float lastInteractionTime = 0f;

    private void Awake()
    {
        playerTransform = transform;
    }

    private void Update()
    {
        CleanupInvalidInteractables();
        UpdateDistances();
        SortInteractablesByPriority();
        UpdateCurrentInteractable();
    }

    public void AddInteractable(IInteractable interactable)
    {
        if (interactable == null) return;

        if (nearbyInteractables.Any(x => x.interactable == interactable))
        {
            Debug.Log($"[PRIORITY] {interactable.InteractionText} already in list");
            return;
        }

        MonoBehaviour mono = interactable as MonoBehaviour;
        if (mono == null) return;

        int priority = GetInteractablePriority(interactable);
        float distance = Vector3.Distance(playerTransform.position, mono.transform.position);

        var newInteractable = new InteractablePriority
        {
            interactable = interactable,
            priority = priority,
            distance = distance,
            gameObject = mono.gameObject
        };

        nearbyInteractables.Add(newInteractable);
        Debug.Log($"[PRIORITY] Added: {interactable.InteractionText} (Prio: {priority}, Dist: {distance:F2})");
    }

    public void RemoveInteractable(IInteractable interactable)
    {
        if (interactable == null) return;

        int removedCount = nearbyInteractables.RemoveAll(x => x.interactable == interactable);

        if (removedCount > 0)
        {
            Debug.Log($"[PRIORITY] Removed: {interactable.InteractionText} ({removedCount} instances)");

            if (currentInteractable == interactable)
            {
                if (currentInteractable != null)
                {
                    currentInteractable.HideUI();
                }
                currentInteractable = null;
            }
        }
    }

    private void CleanupInvalidInteractables()
    {
        int beforeCount = nearbyInteractables.Count;
        nearbyInteractables.RemoveAll(x => !x.IsValid());

        int removed = beforeCount - nearbyInteractables.Count;
        if (removed > 0)
        {
            Debug.Log($"[PRIORITY] Cleaned {removed} invalid objects");
        }
    }

    private void UpdateDistances()
    {
        foreach (var item in nearbyInteractables)
        {
            if (item.IsValid())
            {
                MonoBehaviour mono = item.interactable as MonoBehaviour;
                if (mono != null)
                {
                    item.distance = Vector3.Distance(playerTransform.position, mono.transform.position);
                }
            }
        }
    }

    private int GetInteractablePriority(IInteractable interactable)
    {
        if (interactable is IPickable pickable)
        {
            return pickable.ItemID;
        }

        return 10000 + Mathf.Abs(interactable.GetHashCode() % 1000);
    }

    private void SortInteractablesByPriority()
    {
        nearbyInteractables = nearbyInteractables
            .Where(x => x.IsValid())
            .OrderBy(x => x.priority)
            .ThenBy(x => x.distance)
            .ToList();
    }

    private void UpdateCurrentInteractable()
    {
        if (currentInteractable != null)
        {
            currentInteractable.HideUI();
        }

        if (nearbyInteractables.Count > 0 && nearbyInteractables[0].IsValid())
        {
            var newCurrent = nearbyInteractables[0].interactable;

            if (currentInteractable != newCurrent)
            {
                currentInteractable = newCurrent;
                currentInteractable.ShowUI();

                Debug.Log($"[PRIORITY] New object selected: {currentInteractable.InteractionText} " +
                         $"(ID: {GetInteractableID(currentInteractable)}, Dist: {nearbyInteractables[0].distance:F2})");
            }
        }
        else
        {
            if (currentInteractable != null)
            {
                Debug.Log("[PRIORITY] No object selected");
            }
            currentInteractable = null;
        }
    }

    private int GetInteractableID(IInteractable interactable)
    {
        return interactable is IPickable pickable ? pickable.ItemID : -1;
    }

    public IInteractable GetCurrentInteractable()
    {
        return currentInteractable;
    }

    public void InteractWithCurrent()
    {
        if (Time.time - lastInteractionTime < interactionCooldown)
        {
            Debug.LogWarning("[PRIORITY] Interaction on cooldown!");
            return;
        }

        if (isProcessingInteraction)
        {
            Debug.LogWarning("[PRIORITY] Interaction already in progress!");
            return;
        }

        if (currentInteractable == null)
        {
            Debug.LogWarning("[PRIORITY] No object to interact with!");
            return;
        }

        isProcessingInteraction = true;
        lastInteractionTime = Time.time;

        Debug.Log($"[PRIORITY] Interacting with: {currentInteractable.InteractionText}");

        try
        {
            currentInteractable.Interact();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[PRIORITY] Error during interaction: {e.Message}");
        }
        finally
        {
            StartCoroutine(ResetInteractionLock());
        }
    }

    private System.Collections.IEnumerator ResetInteractionLock()
    {
        yield return new WaitForSeconds(0.2f);
        isProcessingInteraction = false;
    }

    public void DebugInteractables()
    {
        Debug.Log("=== PRIORITY MANAGER DEBUG ===");
        Debug.Log($"Nearby objects: {nearbyInteractables.Count}");
        Debug.Log($"Current object: {(currentInteractable != null ? currentInteractable.InteractionText : "NONE")}");
        Debug.Log($"Processing Interaction: {isProcessingInteraction}");

        for (int i = 0; i < nearbyInteractables.Count; i++)
        {
            var item = nearbyInteractables[i];
            if (!item.IsValid())
            {
                Debug.Log($"{i + 1}. [INVALID]");
                continue;
            }

            string type = item.interactable is IPickable ? "PICKABLE" : "INTERACTABLE";
            int id = GetInteractableID(item.interactable);
            bool isCurrent = item.interactable == currentInteractable;

            Debug.Log($"{i + 1}. {item.interactable.InteractionText} " +
                     $"[ID: {id}, Prio: {item.priority}, Dist: {item.distance:F2}, Type: {type}] " +
                     $"{(isCurrent ? "<<< CURRENT" : "")}");
        }
    }

    [ContextMenu("Force Debug")]
    public void ForceDebug()
    {
        DebugInteractables();
    }

    [ContextMenu("Force Cleanup")]
    public void ForceCleanup()
    {
        CleanupInvalidInteractables();
        Debug.Log($"[PRIORITY] Forced cleanup - {nearbyInteractables.Count} objects remaining");
    }
}