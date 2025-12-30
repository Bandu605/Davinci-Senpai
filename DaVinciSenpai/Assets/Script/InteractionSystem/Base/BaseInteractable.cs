// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/BaseInteractable.cs
// Version: betha 1.1.1
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Abstract base class providing foundational implementation for all interactable objects.
/// Implements the IInteractable interface and handles common interaction patterns including
/// UI management, interaction state, and event propagation. Serves as the parent class
/// for specialized interactables like pickables, chests, and generic interactables.
/// </summary>
public abstract class BaseInteractable : MonoBehaviour, IInteractable
{
    [Header("UI Configuration")]
    [SerializeField] protected GameObject interactionUI;
    [SerializeField] protected string interactionText = "Interact (E)";

    /// <summary>
    /// Public property exposing interaction text to external systems
    /// </summary>
    public string InteractionText => interactionText;

    // Eventi per gestire le interazioni
    public UnityEvent OnInteract;
    public UnityEvent OnShowUI;
    public UnityEvent OnHideUI;

    // Track if this object is being destroyed
    private bool isBeingDestroyed = false;

    /// <summary>
    /// Initialization method that ensures UI starts in hidden state
    /// Can be overridden by derived classes for custom initialization
    /// </summary>
    protected virtual void Start()
    {
        HideUI();
    }

    /// <summary>
    /// Activates interaction UI elements to indicate object is interactable
    /// Virtual to allow custom UI behavior in derived classes
    /// </summary>
    public virtual void ShowUI()
    {
        // Prevent UI operations if object is being destroyed
        if (isBeingDestroyed || this == null) return;

        if (interactionUI != null && interactionUI.gameObject != null)
        {
            interactionUI.SetActive(true);
        }
        OnShowUI?.Invoke();
    }


    /// <summary>
    /// Deactivates interaction UI elements when interaction is no longer possible
    /// Virtual to allow custom UI behavior in derived classes
    /// </summary>
    public virtual void HideUI()
    {
        // Prevent UI operations if object is being destroyed
        if (isBeingDestroyed || this == null) return;

        if (interactionUI != null && interactionUI.gameObject != null)
        {
            interactionUI.SetActive(false);
        }
        OnHideUI?.Invoke();
    }


    /// <summary>
    /// Abstract method that must be implemented by derived classes
    /// Defines the specific interaction behavior for each object type
    /// </summary>
    public abstract void Interact();

    /// <summary>
    /// Public method to set interaction text dynamically
    /// </summary>
    public void SetInteractionText(string newText)
    {
        interactionText = newText;
    }

    /// <summary>
    /// Public method to set interaction UI GameObject dynamically
    /// </summary>
    public void SetInteractionUI(GameObject newUI)
    {
        interactionUI = newUI;
    }

    /// <summary>
    /// Virtual method called when player enters interaction range
    /// Can be overridden for custom behavior
    /// </summary>
    public virtual void OnPlayerEnterRange()
    {
        ShowUI();
    }

    /// <summary>
    /// Virtual method called when player exits interaction range
    /// Can be overridden for custom behavior
    /// </summary>
    public virtual void OnPlayerExitRange()
    {
        HideUI();
    }

    /// <summary>
    /// Called when the object is about to be destroyed
    /// Clean up any UI references and prevent further UI operations
    /// </summary>
    protected virtual void OnDestroy()
    {
        isBeingDestroyed = true;

        // Clean up events to prevent memory leaks
        OnInteract?.RemoveAllListeners();
        OnShowUI?.RemoveAllListeners();
        OnHideUI?.RemoveAllListeners();
    }

    /// <summary>
    /// Safe method to check if this interactable is still valid
    /// Useful for external systems to avoid accessing destroyed objects
    /// </summary>
    public bool IsValid()
    {
        return !isBeingDestroyed && this != null && gameObject != null;
    }
}