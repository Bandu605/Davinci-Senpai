// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/InventoryUI.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;

public class InventoryUI : MonoBehaviour
{
    [Header("UI References")]
    public UIDocument inventoryDocument;
    public StyleSheet inventoryStyleSheet;

    [Header("Managers")]
    private InventoryTabManager tabManager;
    private InventoryListViewManager listViewManager;
    private InventoryPartyManager partyManager;
    private InventoryEquipmentManager equipmentManager;
    private InventoryItemInfoManager itemInfoManager;
    private InventoryUIDataLoader dataLoader;

    private VisualElement root;
    private InventoryTab currentTab = InventoryTab.Weapons;
    private CharacterSlot _selectedCharacterSlot = CharacterSlot.Shito;
    private bool isInitialized = false;

    private void OnEnable()
    {
        Debug.Log("🔔 InventoryUI abilitato");

        if (!isInitialized)
        {
            InitializeUI();
        }
        else
        {
            ShowInventory();
        }

        PlayerInventory.OnInventoryChanged += RefreshUI;
    }

    private void OnDisable()
    {
        Debug.Log("🔕 InventoryUI disabilitato");
        PlayerInventory.OnInventoryChanged -= RefreshUI;
    }

    private void InitializeUI()
    {
        if (inventoryDocument == null)
        {
            inventoryDocument = FindAnyObjectByType<UIDocument>();
            if (inventoryDocument == null)
            {
                Debug.LogError("❌ UIDocument non trovato nella scena!");
                return;
            }
        }

        root = inventoryDocument.rootVisualElement;
        if (root == null)
        {
            Debug.LogError("❌ Root VisualElement non trovato!");
            return;
        }

        InitializeManagers();
        isInitialized = true;
        Debug.Log("✅ InventoryUI completamente inizializzato");
    }

    private void InitializeManagers()
    {
        dataLoader = new InventoryUIDataLoader();
        listViewManager = new InventoryListViewManager(root, OnItemSelected, OnPartyMemberSelected);
        tabManager = new InventoryTabManager(root, OnTabChanged);
        partyManager = new InventoryPartyManager(root, listViewManager);
        equipmentManager = new InventoryEquipmentManager(root);
        itemInfoManager = new InventoryItemInfoManager(root);

        tabManager.SetupTabButtons();
        listViewManager.SetupLists();
        equipmentManager.SetupEquipButton(OnEquipItem);
        equipmentManager.SetupUnequipButtons(OnUnequipItem);

        StartCoroutine(DelayedInitialization());
    }

    private IEnumerator DelayedInitialization()
    {
        yield return null;
        LoadInitialData();
    }

    private void LoadInitialData()
    {
        dataLoader.LoadTestData();

        if (PartyManager.Instance == null)
        {
            Debug.LogWarning("⚠️ PartyManager non ancora inizializzato, riprovo...");
            StartCoroutine(RetryPartyManagerInitialization());
            return;
        }

        partyManager.LoadPartyData();
        tabManager.SwitchToTab(currentTab);
    }

    private IEnumerator RetryPartyManagerInitialization()
    {
        yield return new WaitForSeconds(0.1f);

        if (PartyManager.Instance != null)
        {
            partyManager.LoadPartyData();
            tabManager.SwitchToTab(currentTab);
        }
        else
        {
            Debug.LogError("❌ PartyManager ancora non disponibile dopo il retry");
            tabManager.SwitchToTab(currentTab);
        }
    }

    private void OnUnequipItem(CharacterSlot characterSlot, EquipmentSlot equipmentSlot)
    {
        Debug.Log($"🗑️ Unequip richiesto: {characterSlot} - {equipmentSlot}");
        var equipmentSystem = UnityEngine.Object.FindObjectOfType<EquipmentSystem>();

        if (equipmentSystem != null)
        {
            var equippedItem = equipmentSystem.GetEquippedItem(characterSlot, equipmentSlot);
            var statsBefore = PartyManager.Instance.GetCharacterTotalStats(characterSlot);
            statsBefore.DebugStats($"📊 PRIMA della rimozione - {characterSlot}: ");

            bool success = equipmentSystem.UnequipItem(characterSlot, equipmentSlot);
            if (success)
            {
                Debug.Log($"✅ Oggetto rimosso da {characterSlot} - {equipmentSlot}");

                // AGGIUNGI: Rimani nel tab Party dopo la rimozione
                if (currentTab != InventoryTab.Party)
                {
                    tabManager.SwitchToTab(InventoryTab.Party);
                }

                var statsAfter = PartyManager.Instance.GetCharacterTotalStats(characterSlot);
                statsAfter.DebugStats($"📊 DOPO la rimozione - {characterSlot}: ");

                if (equippedItem != null)
                {
                    equippedItem.isEquipped = false;
                    equippedItem.characterSlot = CharacterSlot.None;
                }

                equipmentManager.UpdateCharacterEquipmentDisplay(characterSlot);
                itemInfoManager.UpdateCharacterInfo(characterSlot);
                RefreshUI();

                Debug.Log($"🎉 {equippedItem?.itemName ?? "Oggetto"} rimosso con successo! Tab Party mantenuto.");
            }
        }
    }

    private void ClearSelectionAndResetInfoPanel()
    {
        listViewManager.DeselectAll();
        itemInfoManager.ShowEmptyItemDetails();
        Debug.Log("🧹 Selezione pulita e info panel resettato");
    }

    private void OnTabChanged(InventoryTab newTab)
    {
        currentTab = newTab;
        Debug.Log($"📘 Tab cliccato: {currentTab}");

        listViewManager.DeselectAll();

        if (currentTab == InventoryTab.Party)
        {
            _selectedCharacterSlot = CharacterSlot.None;

            // 🔥 Mostra il pannello character-info
            itemInfoManager.ShowCharacterInfoPanel();

            // 🔥 MOSTRA lo stato vuoto "Select a Character"
            itemInfoManager.ShowEmptyCharacterDetails();

            // Carica i dati del party
            partyManager.LoadPartyData();

            // FORZA LA VISIBILITÀ DELLA LISTA PARTY
            listViewManager.ShowPartyList();

            // DEBUG
            listViewManager.DebugListViewState();
            partyManager.DebugPartyListView();

            Debug.Log("📊 Tab Party aperto - Mostrando 'Select a Character'");
        }
        else
        {
            itemInfoManager.ShowEmptyItemDetails();
            itemInfoManager.ShowItemInfoPanel();
            dataLoader.LoadTabData(currentTab, listViewManager);
        }
    }

    public void HandleEquipmentFromDialog(InventoryItem item, CharacterSlot characterSlot)
    {
        if (item == null)
        {
            Debug.LogError("❌ Tentativo di equipaggiare un item nullo!");
            return;
        }

        Debug.Log($"🎯 EquipmentFromDialog: {item.itemName} -> {characterSlot}");
        var equipmentSystem = UnityEngine.Object.FindObjectOfType<EquipmentSystem>();

        if (equipmentSystem != null)
        {
            bool success = equipmentSystem.EquipItem(item, characterSlot);
            if (success)
            {
                Debug.Log($"✅ {item.itemName} equipaggiato con successo a {characterSlot}");

                // AGGIUNGI QUESTA RIGA: Sposta sulla tab Party
                SwitchToPartyTabAfterEquip(characterSlot);

                if (PartyManager.Instance != null)
                {
                    CharacterStats newStats = equipmentSystem.GetCharacterStats(characterSlot);
                    PartyManager.Instance.UpdateCharacterStats(characterSlot, newStats);
                    Debug.Log($"📊 Statistiche aggiornate per {characterSlot}");
                    newStats.DebugStats($"Nuove statistiche per {characterSlot}: ");
                }

                equipmentManager.UpdateCharacterEquipmentDisplay(characterSlot);
                itemInfoManager.UpdateCharacterInfo(characterSlot);
                RefreshUI();

                Debug.Log($"🎉 Oggetto {item.itemName} equipaggiato a {characterSlot}! Tab Party attivato.");
            }
            else
            {
                Debug.LogError($"❌ Fallimento nell'equipaggiamento di {item.itemName} a {characterSlot}");
            }
        }
        else
        {
            Debug.LogError("❌ EquipmentSystem non trovato!");
        }
    }

    private void OnItemSelected(InventoryItem item)
    {
        if (item == null)
        {
            itemInfoManager.ShowEmptyItemDetails();
            return;
        }

        Debug.Log($"🎯 Item selezionato: {item?.itemName}");
        itemInfoManager.UpdateItemInfo(item);

        if (item != null && item.IsEquippable())
        {
            itemInfoManager.UpdateEquipButtonForCurrentContext(item, currentTab);
        }
    }

    private void OnPartyMemberSelected(CharacterSlot characterSlot)
    {
        _selectedCharacterSlot = characterSlot;
        partyManager.OnPartyMemberSelected(characterSlot);

        Debug.Log($"🎯 Personaggio selezionato: {characterSlot}");

        if (characterSlot != CharacterSlot.None)
        {
            // 🔥 CORREZIONE: Aggiorna le informazioni del personaggio con statistiche visibili
            itemInfoManager.UpdateCharacterInfo(characterSlot);

            // 🔥 FORZA nuovamente le statistiche per sicurezza
            itemInfoManager.ForceShowStatsForParty();

            // AGGIORNA le statistiche attraverso il PartyManager
            partyManager.UpdateCharacterStatsDisplay(characterSlot);

            // AGGIORNA l'equipaggiamento visualizzato
            equipmentManager.UpdateCharacterEquipmentDisplay(characterSlot);

            Debug.Log($"✅ Personaggio {characterSlot} selezionato - STATISTICHE VISIBILI come per le armi");
        }
        else
        {
            Debug.LogWarning("⚠️ Nessun personaggio valido selezionato");
            // 🔥 CORREZIONE: Mostra comunque le statistiche ma vuote
            itemInfoManager.ForceShowStatsForParty();
            itemInfoManager.ShowEmptyCharacterDetails();
        }
    }

    private void OnEquipItem()
    {
        var selectedItem = listViewManager.GetSelectedItem();

        if (selectedItem != null && currentTab == InventoryTab.Party && _selectedCharacterSlot != CharacterSlot.None)
        {
            HandleItemEquipToCharacter(selectedItem, _selectedCharacterSlot);
            itemInfoManager.UpdateCharacterInfo(_selectedCharacterSlot);
        }
    }

    public void HandleItemEquipToCharacter(InventoryItem item, CharacterSlot characterSlot)
    {
        if (item == null)
        {
            Debug.LogError("❌ Tentativo di equipaggiare un item nullo!");
            return;
        }

        Debug.Log($"🎯 HandleItemEquipToCharacter chiamato per: {item.itemName} -> {characterSlot}");
        var equipmentSystem = UnityEngine.Object.FindObjectOfType<EquipmentSystem>();

        if (equipmentSystem != null)
        {
            bool success = equipmentSystem.EquipItem(item, characterSlot);
            if (success)
            {
                Debug.Log($"✅ {item.itemName} equipaggiato con successo a {characterSlot}");

                // AGGIUNGI QUESTA RIGA: Sposta sulla tab Party
                SwitchToPartyTabAfterEquip(characterSlot);

                // Rimuovi queste righe che deselezionano tutto:
                // listViewManager.DeselectAll();
                // itemInfoManager.ShowEmptyItemDetails();

                equipmentManager.UpdateCharacterEquipmentDisplay(characterSlot);
                itemInfoManager.UpdateCharacterInfo(characterSlot);
                RefreshUI();

                Debug.Log($"🎉 Oggetto {item.itemName} equipaggiato a {characterSlot}! Tab Party attivato.");
            }
            else
            {
                Debug.LogError($"❌ Fallimento nell'equipaggiamento di {item.itemName} a {characterSlot}");
            }
        }
        else
        {
            Debug.LogError("❌ EquipmentSystem non trovato!");
        }
    }

    private void SwitchToPartyTabAfterEquip(CharacterSlot characterSlot)
    {
        Debug.Log($"🔀 Passaggio al tab Party dopo equipaggiamento di {characterSlot}");

        // Cambia al tab Party
        tabManager.SwitchToTab(InventoryTab.Party);

        // Seleziona il personaggio a cui è stato equipaggiato l'oggetto
        _selectedCharacterSlot = characterSlot;

        // Forza l'aggiornamento della selezione nel party
        OnPartyMemberSelected(characterSlot);

        // Aggiorna la visualizzazione
        itemInfoManager.UpdateCharacterInfo(characterSlot);
        equipmentManager.UpdateCharacterEquipmentDisplay(characterSlot);

        Debug.Log($"✅ Ora sei nel tab Party con {characterSlot} selezionato");
    }

    public void HandleItemEquip(InventoryItem item)
    {
        if (item == null)
        {
            Debug.LogError("❌ Tentativo di equipaggiare un item nullo!");
            return;
        }

        Debug.Log($"🎯 HandleItemEquip chiamato per: {item.itemName}");

        if (currentTab == InventoryTab.Party && _selectedCharacterSlot != CharacterSlot.None)
        {
            HandleItemEquipToCharacter(item, _selectedCharacterSlot);
        }
        else
        {
            SwitchToPartyTabForEquip(item);
        }
    }

    private void SwitchToPartyTabForEquip(InventoryItem item)
    {
        Debug.Log($"🔀 Passaggio al tab Party per equipaggiare: {item.itemName}");

        tabManager.SwitchToTab(InventoryTab.Party);

        var partyMembers = PartyManager.Instance?.GetActivePartyMembers();
        if (partyMembers != null && partyMembers.Count > 0)
        {
            _selectedCharacterSlot = partyMembers[0].characterSlot;
            StartCoroutine(EquipAfterTabSwitch(item, _selectedCharacterSlot));
        }
        else
        {
            Debug.LogWarning("⚠️ Nessun personaggio disponibile nel party!");
        }
    }

    private IEnumerator EquipAfterTabSwitch(InventoryItem item, CharacterSlot characterSlot)
    {
        yield return null;
        HandleItemEquipToCharacter(item, characterSlot);
    }

    public void RefreshUI()
    {
        Debug.Log("🔄 Refresh UI chiamato");

        listViewManager.DeselectAll();
        itemInfoManager.ShowEmptyItemDetails();

        switch (currentTab)
        {
            case InventoryTab.Collectibles:
                dataLoader.LoadCollectiblesData(listViewManager);
                break;
            case InventoryTab.Party:
                partyManager.LoadPartyData();
                break;
            default:
                dataLoader.LoadTabData(currentTab, listViewManager);
                break;
        }

        Debug.Log("✅ UI aggiornata");
    }

    public void RefreshPartyData()
    {
        Debug.Log("🔄 RefreshPartyData chiamato");
        partyManager?.RefreshPartyData();

        if (currentTab == InventoryTab.Party && _selectedCharacterSlot != CharacterSlot.None)
        {
            equipmentManager?.UpdateCharacterEquipmentDisplay(_selectedCharacterSlot);
            itemInfoManager?.UpdateCharacterInfo(_selectedCharacterSlot);
        }
    }

    public void ShowInventory()
    {
        if (root != null)
        {
            root.style.display = DisplayStyle.Flex;
            RefreshUI();
        }
    }

    public void HideInventory()
    {
        if (root != null)
        {
            root.style.display = DisplayStyle.None;
        }
    }

    [ContextMenu("Debug Test Items")]
    private void DebugTestItems() => dataLoader.DebugTestItems();

    public void ForceRefreshUI()
    {
        Debug.Log("🔄 ForceRefreshUI chiamato - aggiornamento da PlayerInventory");
        RefreshUI();
    }

    [ContextMenu("Debug Party State")]
    private void DebugPartyState()
    {
        Debug.Log($"🔍 Debug Party State:");
        Debug.Log($"- Current Tab: {currentTab}");
        Debug.Log($"- Selected Character: {_selectedCharacterSlot}");
    }

    private void ForceShowEquipButton(InventoryItem item)
    {
        if (item == null) return;

        Debug.Log($"🔄 ForceShowEquipButton per: {item.itemName}");
        Debug.Log($"   - Equipaggiabile: {item.IsEquippable()}");
        Debug.Log($"   - Slot: {item.equipSlot}");
        Debug.Log($"   - Tab corrente: {currentTab}");

        if (item.IsEquippable() && currentTab != InventoryTab.Party)
        {
            itemInfoManager.UpdateItemInfo(item);

            var root = inventoryDocument.rootVisualElement;
            var equipBtn = root.Q<Button>("equip-button");
            if (equipBtn != null)
            {
                equipBtn.style.display = DisplayStyle.Flex;
                Debug.Log("✅ Pulsante equip forzato a DisplayStyle.Flex");
            }
        }
    }

    [ContextMenu("Debug Equip Button")]
    public void DebugEquipButton()
    {
        Debug.Log("=== DEBUG EQUIP BUTTON ===");

        Debug.Log($"ItemInfoManager: {itemInfoManager != null}");

        var selectedItem = listViewManager?.GetSelectedItem();
        Debug.Log($"Selected Item: {selectedItem?.itemName ?? "NONE"}");
        Debug.Log($"Is Item Equippable: {selectedItem?.IsEquippable() ?? false}");
        Debug.Log($"Current Tab: {currentTab}");

        var root = inventoryDocument?.rootVisualElement;
        if (root != null)
        {
            var actionButtons = root.Q<VisualElement>("action-buttons");
            Debug.Log($"Action Buttons container: {actionButtons != null}");

            var equipButton = root.Q<Button>("equip-button");
            Debug.Log($"Equip Button found: {equipButton != null}");
            Debug.Log($"Equip Button display: {equipButton?.style.display ?? DisplayStyle.None}");
        }
    }

    public CharacterSlot GetSelectedCharacter()
    {
        return _selectedCharacterSlot;
    }

    public void ForceUnequipRefresh(CharacterSlot characterSlot, EquipmentSlot equipmentSlot)
    {
        Debug.Log($"🔄 ForceUnequipRefresh per {characterSlot} - {equipmentSlot}");

        equipmentManager.UpdateCharacterEquipmentDisplay(characterSlot);
        itemInfoManager.UpdateCharacterInfo(characterSlot);
        RefreshUI();

        Debug.Log($"✅ UI aggiornata dopo rimozione equipaggiamento");
    }

    [ContextMenu("Debug Party ListView")]
    public void DebugPartyListView()
    {
        if (partyManager != null)
        {
            partyManager.DebugPartyListView();
        }
        if (listViewManager != null)
        {
            listViewManager.DebugListViewState();
        }

        // Verifica la UI
        var root = inventoryDocument?.rootVisualElement;
        if (root != null)
        {
            var partyList = root.Q<ListView>("party-list");
            var itemsList = root.Q<ListView>("items-list");

            Debug.Log($"=== UI STATE ===");
            Debug.Log($"Party List: {partyList != null} - Display: {partyList?.style.display}");
            Debug.Log($"Items List: {itemsList != null} - Display: {itemsList?.style.display}");
            Debug.Log($"Current Tab: {currentTab}");
        }
    }

    [ContextMenu("Test Character Selection")]
    public void TestCharacterSelection()
    {
        Debug.Log("=== TEST CHARACTER SELECTION ===");

        if (PartyManager.Instance != null)
        {
            var partyMembers = PartyManager.Instance.GetActivePartyMembers();
            Debug.Log($"Party members available: {partyMembers.Count}");

            if (partyMembers.Count > 0)
            {
                var testCharacter = partyMembers[0].characterSlot;
                Debug.Log($"Testing selection for: {testCharacter}");

                // Simula la selezione
                OnPartyMemberSelected(testCharacter);
            }
        }

        // Verifica lo stato UI
        var charInfoPanel = root.Q<VisualElement>("character-info");
        var itemInfoPanel = root.Q<VisualElement>("item-info");

        Debug.Log($"Character Info Panel: {charInfoPanel?.style.display}");
        Debug.Log($"Item Info Panel: {itemInfoPanel?.style.display}");
    }

    [ContextMenu("Debug Character Stats Visibility")]
    public void DebugCharacterStatsVisibility()
    {
        Debug.Log("=== DEBUG CHARACTER STATS VISIBILITY ===");

        var root = inventoryDocument?.rootVisualElement;
        if (root == null) return;

        // Verifica il pannello character-info
        var characterInfoPanel = root.Q<VisualElement>("character-info");
        Debug.Log($"Character Info Panel: {characterInfoPanel != null} - Display: {characterInfoPanel?.style.display}");

        // Verifica tutte le label delle statistiche
        var statsLabels = new (string name, Label label)[]
        {
        ("HP", root.Q<Label>("char-hp")),
        ("Agility", root.Q<Label>("char-agility")),
        ("Strength", root.Q<Label>("char-strength")),
        ("Magic", root.Q<Label>("char-magic")),
        ("Accuracy", root.Q<Label>("char-accuracy"))
        };

        foreach (var stat in statsLabels)
        {
            if (stat.label != null)
            {
                Debug.Log($"📊 {stat.name}: '{stat.label.text}' - Display: {stat.label.style.display}, Visible: {stat.label.resolvedStyle.visibility}");
            }
            else
            {
                Debug.LogError($"❌ {stat.name} label non trovata!");
            }
        }

        // Verifica i container delle statistiche
        var statsContainer = root.Q<VisualElement>("stats-container");
        var charStatsSection = root.Q<VisualElement>("char-stats");

        Debug.Log($"Stats Container: {statsContainer != null} - Display: {statsContainer?.style.display}");
        Debug.Log($"Char Stats Section: {charStatsSection != null} - Display: {charStatsSection?.style.display}");
    }

    [ContextMenu("Debug Stats Visibility State")]
    public void DebugStatsVisibilityState()
    {
        Debug.Log("=== DEBUG STATS VISIBILITY STATE ===");
        Debug.Log($"Current Tab: {currentTab}");
        Debug.Log($"Selected Character: {_selectedCharacterSlot}");

        var root = inventoryDocument?.rootVisualElement;
        if (root == null) return;

        var statsSection = root.Q<VisualElement>("stats-section");
        Debug.Log($"Stats Section: {statsSection != null} - Display: {statsSection?.style.display}");

        var characterInfoPanel = root.Q<VisualElement>("character-info");
        Debug.Log($"Character Info Panel: {characterInfoPanel != null} - Display: {characterInfoPanel?.style.display}");

        // Verifica le singole statistiche
        var statsToCheck = new string[] { "char-hp", "char-agility", "char-strength", "char-magic", "char-accuracy" };
        foreach (var statName in statsToCheck)
        {
            var statElement = root.Q<Label>(statName);
            if (statElement != null)
            {
                Debug.Log($"📊 {statName}: '{statElement.text}' - Display: {statElement.style.display}");
            }
        }
    }

    [ContextMenu("Force Show Party Stats")]
    public void ForceShowPartyStats()
    {
        Debug.Log("🔥 FORZATURA MANUALE STATISTICHE PARTY");

        if (itemInfoManager != null)
        {
            itemInfoManager.ForceShowStatsForParty();
        }

        if (partyManager != null && _selectedCharacterSlot != CharacterSlot.None)
        {
            partyManager.UpdateCharacterStatsDisplay(_selectedCharacterSlot);
        }

        DebugStatsVisibilityState();
    }
}