// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/InventoryUIComponent/InventoryEquipmentManager.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine.UIElements;
using UnityEngine;

/// <summary>
/// Manager specializzato per la gestione dell'equipaggiamento all'interno dell'interfaccia inventario.
/// Responsabile della visualizzazione, equipaggiamento e rimozione di oggetti dagli slot equipaggiamento dei personaggi.
/// </summary>
/// <remarks>
/// Coordina con EquipmentSystem per le operazioni di equip/unequip e gestisce l'aggiornamento in tempo reale
/// della UI degli slot equipaggiamento. Implementa pattern di separazione delle responsabilità per la UI.
/// </remarks>
public class InventoryEquipmentManager
{
    // ===================================
    // PRIVATE FIELDS
    // ===================================

    private VisualElement root;                // Elemento radice della UI inventario
    private VisualElement weaponSlot;          // Slot visuale per le armi
    private VisualElement armorSlot;           // Slot visuale per le armature
    private VisualElement shieldSlot;          // Slot visuale per gli scudi

    // ===================================
    // CONSTRUCTOR & INITIALIZATION
    // ===================================

    /// <summary>
    /// Costruttore che inizializza il manager con l'elemento radice UI
    /// </summary>
    /// <param name="root">VisualElement radice dell'interfaccia inventario</param>
    public InventoryEquipmentManager(VisualElement root)
    {
        this.root = root;
        InitializeEquipmentSlots();
    }

    /// <summary>
    /// Inizializza i riferimenti agli slot equipaggiamento dalla gerarchia UI
    /// </summary>
    /// <remarks>
    /// Ricerca gli elementi tramite query UQueryBuilder per garantire robustezza
    /// </remarks>
    private void InitializeEquipmentSlots()
    {
        weaponSlot = root.Q<VisualElement>("weapon-slot");
        armorSlot = root.Q<VisualElement>("armor-slot");
        shieldSlot = root.Q<VisualElement>("shield-slot");
    }

    // ===================================
    // PUBLIC INTERFACE - SETUP
    // ===================================

    /// <summary>
    /// Configura il pulsante di equipaggiamento principale con callback personalizzata
    /// </summary>
    /// <param name="onEquipClicked">Callback eseguita al click del pulsante equip</param>
    /// <remarks>
    /// Associa l'evento clicked del pulsante alla funzione fornita
    /// </remarks>
    public void SetupEquipButton(System.Action onEquipClicked)
    {
        var equipButton = root.Q<Button>("equip-button");
        if (equipButton != null)
        {
            equipButton.clicked += onEquipClicked;
            Debug.Log("✅ Equip button configurato");
        }
        else
        {
            Debug.LogWarning("⚠️ Equip button non trovato");
        }
    }

    /// <summary>
    /// Configura i pulsanti di rimozione equipaggiamento per tutti gli slot
    /// </summary>
    /// <param name="onUnequipClicked">Callback eseguita alla rimozione equipaggiamento</param>
    /// <remarks>
    /// Crea dinamicamente i pulsanti se non esistenti e li configura per ogni slot
    /// </remarks>
    public void SetupUnequipButtons(System.Action<CharacterSlot, EquipmentSlot> onUnequipClicked)
    {
        SetupUnequipButtonForSlot("weapon-slot", EquipmentSlot.Weapon, onUnequipClicked);
        SetupUnequipButtonForSlot("armor-slot", EquipmentSlot.Armor, onUnequipClicked);
        SetupUnequipButtonForSlot("shield-slot", EquipmentSlot.Shield, onUnequipClicked);
    }

    // ===================================
    // PUBLIC INTERFACE - OPERATIONS
    // ===================================

    /// <summary>
    /// Aggiorna la visualizzazione dell'equipaggiamento per un personaggio specifico
    /// </summary>
    /// <param name="characterSlot">Personaggio di cui visualizzare l'equipaggiamento</param>
    /// <remarks>
    /// Recupera gli oggetti equipaggiati da EquipmentSystem e aggiorna gli slot UI corrispondenti
    /// </remarks>
    public void UpdateCharacterEquipmentDisplay(CharacterSlot characterSlot)
    {
        Debug.Log($"🔄 UpdateCharacterEquipmentDisplay chiamato per: {characterSlot}");

        var equipmentSystem = Object.FindAnyObjectByType<EquipmentSystem>();
        if (equipmentSystem != null)
        {
            // Recupera gli oggetti equipaggiati
            var weapon = equipmentSystem.GetEquippedItem(characterSlot, EquipmentSlot.Weapon);
            var armor = equipmentSystem.GetEquippedItem(characterSlot, EquipmentSlot.Armor);
            var shield = equipmentSystem.GetEquippedItem(characterSlot, EquipmentSlot.Shield);

            Debug.Log($"🎯 Equipment per {characterSlot}: Weapon={weapon?.itemName}, Armor={armor?.itemName}, Shield={shield?.itemName}");

            // Aggiorna ogni slot
            UpdateEquipmentSlotDisplay("weapon-slot", weapon);
            UpdateEquipmentSlotDisplay("armor-slot", armor);
            UpdateEquipmentSlotDisplay("shield-slot", shield);
        }
        else
        {
            Debug.LogError("❌ EquipmentSystem non trovato!");
        }
    }

    /// <summary>
    /// Equipaggia un oggetto a un personaggio specifico
    /// </summary>
    /// <param name="item">Oggetto da equipaggiare</param>
    /// <param name="characterSlot">Personaggio destinatario</param>
    /// <remarks>
    /// Delega l'operazione a EquipmentSystem e aggiorna la UI in caso di successo
    /// </remarks>
    public void EquipItemToCharacter(InventoryItem item, CharacterSlot characterSlot)
    {
        var equipmentSystem = Object.FindAnyObjectByType<EquipmentSystem>();
        if (equipmentSystem != null)
        {
            bool success = equipmentSystem.EquipItem(item, characterSlot);
            if (success)
            {
                UpdateCharacterEquipmentDisplay(characterSlot);
                Debug.Log($"✅ Equipped {item.itemName} to {characterSlot}");
            }
        }
    }

    // ===================================
    // PRIVATE HELPER METHODS - UI UPDATES
    // ===================================

    /// <summary>
    /// Aggiorna la visualizzazione di uno slot equipaggiamento specifico
    /// </summary>
    /// <param name="slotName">Nome dello slot UI</param>
    /// <param name="item">Oggetto da visualizzare (null per slot vuoto)</param>
    /// <remarks>
    /// Gestisce icona, nome e stato del pulsante unequip per lo slot
    /// </remarks>
    private void UpdateEquipmentSlotDisplay(string slotName, InventoryItem item)
    {
        var slotElement = root.Q<VisualElement>(slotName);
        if (slotElement != null)
        {
            var icon = slotElement.Q<VisualElement>("slot-icon");
            var nameLabel = slotElement.Q<Label>("slot-item-name");

            Debug.Log($"🎯 Aggiornamento slot {slotName}: Item={item?.itemName}, Icon={icon != null}, NameLabel={nameLabel != null}");

            if (item != null)
            {
                if (icon != null)
                {
                    if (item.itemIcon != null)
                    {
                        icon.style.backgroundImage = new StyleBackground(item.itemIcon);
                        icon.style.display = DisplayStyle.Flex;
                        Debug.Log($"✅ Icona impostata per {item.itemName}");
                    }
                    else
                    {
                        icon.style.backgroundImage = null;
                        icon.style.backgroundColor = new StyleColor(Color.gray);
                        Debug.LogWarning($"⚠️ Nessuna icona per {item.itemName}");
                    }
                }
                if (nameLabel != null)
                {
                    nameLabel.text = item.itemName;
                    Debug.Log($"✅ Nome impostato: {item.itemName}");
                }

                // Mostra il pulsante unequip quando c'è un oggetto equipaggiato
                ShowUnequipButton(slotElement, true);
            }
            else
            {
                if (icon != null)
                {
                    icon.style.backgroundImage = null;
                    icon.style.backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 0.5f));
                    icon.style.display = DisplayStyle.Flex;
                }
                if (nameLabel != null)
                {
                    nameLabel.text = "Empty";
                    Debug.Log($"✅ Slot {slotName} resettato a Empty");
                }

                // Nascondi il pulsante unequip quando lo slot è vuoto
                ShowUnequipButton(slotElement, false);
            }
        }
        else
        {
            Debug.LogError($"❌ Slot element non trovato: {slotName}");
        }
    }

    /// <summary>
    /// Configura il pulsante di rimozione per uno slot specifico
    /// </summary>
    /// <param name="slotName">Nome dello slot UI</param>
    /// <param name="slotType">Tipo di equipaggiamento (Weapon/Armor/Shield)</param>
    /// <param name="onUnequipClicked">Callback per la rimozione</param>
    /// <remarks>
    /// Crea il pulsante dinamicamente se non esiste e gestisce la logica di conferma
    /// </remarks>
    private void SetupUnequipButtonForSlot(string slotName, EquipmentSlot slotType, System.Action<CharacterSlot, EquipmentSlot> onUnequipClicked)
    {
        var slotElement = root.Q<VisualElement>(slotName);
        if (slotElement != null)
        {
            var unequipButton = slotElement.Q<Button>("unequip-button");
            if (unequipButton == null)
            {
                // Crea il pulsante se non esiste
                unequipButton = new Button();
                unequipButton.name = "unequip-button";
                unequipButton.text = "X";
                unequipButton.AddToClassList("unequip-button");
                unequipButton.style.display = DisplayStyle.None; // Nascosto di default
                unequipButton.tooltip = "Rimuovi equipaggiamento";

                slotElement.Add(unequipButton);
                Debug.Log($"✅ Creato pulsante unequip per {slotName}");
            }

            // Memorizza il tipo di slot nei dati dell'utente
            unequipButton.userData = slotType;
            unequipButton.clicked += () => {
                var currentCharacter = GetCurrentSelectedCharacter();
                if (currentCharacter != CharacterSlot.None)
                {
                    // Conferma prima di rimuovere
                    if (ShowUnequipConfirmation(currentCharacter, slotType))
                    {
                        onUnequipClicked?.Invoke(currentCharacter, slotType);
                    }
                }
            };
        }
    }

    // ===================================
    // PRIVATE HELPER METHODS - UTILITIES
    // ===================================

    /// <summary>
    /// Mostra/nasconde il pulsante unequip in base allo stato dello slot
    /// </summary>
    /// <param name="slotElement">Elemento UI dello slot</param>
    /// <param name="show">True per mostrare, False per nascondere</param>
    /// <remarks>
    /// Controlla la visibilità del pulsante di rimozione
    /// </remarks>
    private void ShowUnequipButton(VisualElement slotElement, bool show)
    {
        var unequipButton = slotElement.Q<Button>("unequip-button");
        if (unequipButton != null)
        {
            unequipButton.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    /// <summary>
    /// Implementa la logica di conferma per la rimozione dell'equipaggiamento
    /// </summary>
    /// <param name="characterSlot">Personaggio interessato</param>
    /// <param name="slot">Slot da cui rimuovere l'equipaggiamento</param>
    /// <returns>True se l'operazione è confermata, False altrimenti</returns>
    /// <remarks>
    /// Attualmente logga la conferma, può essere esteso con dialog UI interattivi
    /// </remarks>
    private bool ShowUnequipConfirmation(CharacterSlot characterSlot, EquipmentSlot slot)
    {
        var equipmentSystem = UnityEngine.Object.FindObjectOfType<EquipmentSystem>();
        var equippedItem = equipmentSystem?.GetEquippedItem(characterSlot, slot);

        if (equippedItem != null)
        {
            // Puoi implementare un dialog di conferma qui
            Debug.Log($"⚠️ Conferma rimozione: {equippedItem.itemName} da {characterSlot}");
            return true; // Per ora ritorna sempre true, puoi implementare un dialog UI
        }

        return false;
    }

    /// <summary>
    /// Ottiene il personaggio attualmente selezionato nell'interfaccia inventario
    /// </summary>
    /// <returns>Slot del personaggio selezionato o CharacterSlot.None se non disponibile</returns>
    /// <remarks>
    /// Si integra con InventoryUI per mantenere la coerenza della selezione
    /// </remarks>
    private CharacterSlot GetCurrentSelectedCharacter()
    {
        // Implementa la logica per ottenere il personaggio attualmente selezionato
        var inventoryUI = Object.FindAnyObjectByType<InventoryUI>();
        if (inventoryUI != null)
        {
            return inventoryUI.GetSelectedCharacter();
        }
        return CharacterSlot.Shito; // Fallback predefinito
    }
}