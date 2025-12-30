// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/BasePickable.cs
// Version: betha 1.0.1
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Base per tutti i pickable (SimplePickable, ecc.)
/// Gestisce i dati dell'item e la logica di pickup.
/// </summary>
public class BasePickable : BaseInteractable, IPickable
{
    [Header("Item Base Info")]
    [SerializeField] protected string itemName;
    [SerializeField] protected int itemID;
    [SerializeField] protected Sprite itemIcon;
    [TextArea]
    [SerializeField] protected string itemDescription;
    [SerializeField] protected ItemRarity rarity = ItemRarity.Common;

    [Header("Item Stats")]
    [SerializeField] protected int hpModifier;
    [SerializeField] protected int agiModifier;
    [SerializeField] protected int strModifier;
    [SerializeField] protected int magModifier;
    [SerializeField] protected int accModifier;

    [Header("Equip Settings")]
    [SerializeField] protected int requiredLevel = 1;
    [SerializeField] protected bool isQuestItem = false;
    [SerializeField] protected EquipmentSlot equipSlot = EquipmentSlot.None;
    [SerializeField] protected CharacterSlot characterSlot = CharacterSlot.None;

    [Header("Pickup Settings")]
    [SerializeField] protected bool destroyOnPickup = true;
    [SerializeField] protected float disableDelay = 0.05f;

    protected bool isBeingPickedUp = false;
    protected bool hasBeenPickedUp = false;
    protected SaveableEntity saveableEntity;

    // =======================
    //  PUBLIC PROPERTIES
    // =======================

    public string ItemName => itemName;
    public int ItemID => itemID;

    public Sprite ItemIcon => itemIcon;
    public string ItemDescription => itemDescription;
    public ItemRarity Rarity => rarity;

    public int RequiredLevel => requiredLevel;
    public bool IsQuestItem => isQuestItem;
    public EquipmentSlot EquipSlot => equipSlot;
    public CharacterSlot CharacterSlot => characterSlot;

    public int HPModifier => hpModifier;
    public int AGIModifier => agiModifier;
    public int STRModifier => strModifier;
    public int MAGModifier => magModifier;
    public int ACCModifier => accModifier;

    protected virtual void Awake()
    {
        saveableEntity = GetComponent<SaveableEntity>();
    }

    // =========================================
    //            INTERACTION / PICKUP
    // =========================================

    public override void Interact()
    {
        if (isBeingPickedUp || hasBeenPickedUp)
        {
            Debug.Log($"[BasePickable] Interact ignorato - già raccolto: {name}");
            return;
        }

        Debug.Log($"[BasePickable] Interact su {itemName} (ID: {itemID})");
        TryPickup();
    }

    protected virtual void TryPickup()
    {
        var inventory = PlayerInventory.Instance ?? FindAnyObjectByType<PlayerInventory>();
        if (inventory == null)
        {
            Debug.LogError("[BasePickable] PlayerInventory non trovato, impossibile raccogliere l'oggetto");
            Debug.LogWarning("[BasePickable] Pickup FAILED: Inventario non disponibile");
            OnPickupFailed();
            return;
        }

        InventoryItem invItem = CreateInventoryItem();

        if (inventory.AddItem(invItem))
        {
            Debug.Log($"[BasePickable] Oggetto aggiunto a inventario: {invItem.itemName} ({invItem.itemID})");
            StartCoroutine(HandlePickupSuccess());
        }
        else
        {
            Debug.LogWarning("[BasePickable] Pickup FAILED: AddItem ha restituito false (inventario pieno o errore)");
            OnPickupFailed();
        }
    }

    /// <summary>
    /// Crea l'InventoryItem a partire dai dati serializzati sul prefab.
    /// ⚠️ IMPORTANTE: il DevConsole usa la Reflection su questo metodo (NonPublic)!
    /// </summary>
    private InventoryItem CreateInventoryItem()
    {
        InventoryItem item = new InventoryItem(
            itemName,
            itemID,
            itemIcon,
            itemDescription,
            hpModifier,
            agiModifier,
            strModifier,
            magModifier,
            accModifier,
            rarity
        );

        item.requiredLevel = requiredLevel;
        item.isQuestItem = isQuestItem;
        item.equipSlot = equipSlot;
        item.characterSlot = characterSlot;

        if (string.IsNullOrEmpty(item.uniqueID))
        {
            item.uniqueID = System.Guid.NewGuid().ToString();
        }

        return item;
    }

    protected virtual System.Collections.IEnumerator HandlePickupSuccess()
    {
        isBeingPickedUp = true;
        hasBeenPickedUp = true;

        Debug.Log($"[BasePickable] Pickup SUCCESS su {name}");

        yield return new WaitForSeconds(disableDelay);

        DisableComponentsAfterPickup();

        if (destroyOnPickup)
        {
            Destroy(gameObject);
        }
    }

    protected virtual void DisableComponentsAfterPickup()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.detectCollisions = false;
        }

        foreach (var rend in GetComponentsInChildren<Renderer>())
        {
            rend.enabled = false;
        }
    }

    /// <summary>
    /// Chiamato quando il pickup fallisce (inventario pieno, nessun inventory, ecc.)
    /// Sovrascrivibile da SimplePickable e derivati.
    /// </summary>
    protected virtual void OnPickupFailed()
    {
        Debug.LogWarning($"[BasePickable] OnPickupFailed chiamato per {name}");
        isBeingPickedUp = false;
    }

    // =======================
    //  DEBUG / CONTEXT MENU
    // =======================

    [ContextMenu("Try Simulate Pickup")]
    public void DebugTryPickup()
    {
        Debug.Log("[BasePickable] DebugTryPickup()");
        TryPickup();
    }

    [ContextMenu("Debug Item Data")]
    public void DebugItemData()
    {
        Debug.Log($"=== DEBUG ITEM DATA: {itemName} (ID: {itemID}) ===");
        Debug.Log($"Rarity: {rarity}");
        Debug.Log($"ReqLevel: {requiredLevel}, QuestItem: {isQuestItem}");
        Debug.Log($"EquipSlot: {equipSlot}, CharacterSlot: {characterSlot}");
        Debug.Log($"Stats -> HP:{hpModifier} AGI:{agiModifier} STR:{strModifier} MAG:{magModifier} ACC:{accModifier}");
        Debug.Log($"Icon: {(itemIcon != null ? itemIcon.name : "NULL")}");
    }
}
