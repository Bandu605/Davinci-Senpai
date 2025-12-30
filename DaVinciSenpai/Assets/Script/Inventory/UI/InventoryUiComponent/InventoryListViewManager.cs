// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/InventoryUIComponent/InventoryListViewManager.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Manager specializzato per la gestione delle liste visuali (ListView) all'interno dell'inventario.
/// Responsabile della creazione, aggiornamento e interazione con le liste degli oggetti e dei membri del party.
/// </summary>
/// <remarks>
/// Implementa due ListView principali:
/// 1. Lista oggetti: visualizza tutti gli oggetti posseduti dal giocatore
/// 2. Lista party: visualizza i membri del party con relativi dettagli e portrait
/// Utilizza pattern di delegati per gestire la selezione degli elementi.
/// </remarks>
public class InventoryListViewManager
{
    // ===================================
    // PRIVATE FIELDS
    // ===================================

    private VisualElement root;                                            // Elemento radice della UI
    private Action<InventoryItem> onItemSelected;                          // Callback per selezione oggetti
    private Action<CharacterSlot> onPartyMemberSelected;                   // Callback per selezione membri party

    private ListView itemsList;                                            // ListView per gli oggetti dell'inventario
    private ListView partyList;                                            // ListView per i membri del party

    private List<InventoryItem> currentItems = new List<InventoryItem>();  // Cache degli oggetti correnti
    private List<CharacterSlot> partyMembers = new List<CharacterSlot>();  // Cache dei membri del party

    // Dizionario per i colori di rarità degli oggetti
    private readonly Dictionary<ItemRarity, string> rarityColors = new Dictionary<ItemRarity, string>
    {
        { ItemRarity.Common, "#808080" },      // Grigio
        { ItemRarity.Uncommon, "#00FF00" },    // Verde
        { ItemRarity.Rare, "#0070DD" },        // Blu
        { ItemRarity.Epic, "#A335EE" },        // Viola
        { ItemRarity.Legendary, "#FF8000" }    // Arancione
    };

    // ===================================
    // CONSTRUCTOR
    // ===================================

    /// <summary>
    /// Costruttore principale che inizializza il manager con le callback necessarie
    /// </summary>
    /// <param name="root">Elemento radice della UI inventario</param>
    /// <param name="onItemSelected">Callback per selezione oggetto</param>
    /// <param name="onPartyMemberSelected">Callback per selezione membro party</param>
    public InventoryListViewManager(VisualElement root, Action<InventoryItem> onItemSelected, Action<CharacterSlot> onPartyMemberSelected)
    {
        this.root = root;
        this.onItemSelected = onItemSelected;
        this.onPartyMemberSelected = onPartyMemberSelected;
        InitializeLists();
    }

    // ===================================
    // INITIALIZATION METHODS
    // ===================================

    /// <summary>
    /// Inizializza i riferimenti alle ListView dalla gerarchia UI
    /// </summary>
    private void InitializeLists()
    {
        itemsList = root.Q<ListView>("items-list");
        partyList = root.Q<ListView>("party-list");
    }

    /// <summary>
    /// Configura entrambe le ListView con le proprietà e i callback necessari
    /// </summary>
    public void SetupLists()
    {
        SetupItemsList();
        SetupPartyList();
    }

    // ===================================
    // ITEMS LIST CONFIGURATION
    // ===================================

    /// <summary>
    /// Configura la ListView per gli oggetti dell'inventario
    /// </summary>
    /// <remarks>
    /// Imposta altezza fissa, factory methods per la creazione degli elementi,
    /// e callback per la gestione della selezione
    /// </remarks>
    private void SetupItemsList()
    {
        if (itemsList == null)
        {
            Debug.LogError("❌ ItemsList non trovato!");
            return;
        }

        itemsList.fixedItemHeight = 60;
        itemsList.makeItem = MakeItemEntry;
        itemsList.bindItem = BindItemEntry;
        itemsList.selectionChanged += OnItemsSelectionChanged;
        itemsList.itemsSource = currentItems;
        Debug.Log("✅ ItemsList configurato");
    }

    /// <summary>
    /// Configura la ListView per i membri del party
    /// </summary>
    /// <remarks>
    /// Imposta le dimensioni, i factory methods e gestisce il rebuid per garantire
    /// la corretta visualizzazione dei dati
    /// </remarks>
    private void SetupPartyList()
    {
        if (partyList == null)
        {
            Debug.LogError("❌ PartyList non trovato!");
            return;
        }

        Debug.Log("🔧 Configurazione PartyList...");

        // IMPOSTA IL TIPO CORRETTO PER GLI ELEMENTI
        partyList.makeItem = MakePartyEntry;
        partyList.bindItem = BindPartyEntry;
        partyList.selectionChanged += OnPartySelectionChanged;
        partyList.fixedItemHeight = 80;
        partyList.selectionType = SelectionType.Single;

        // IMPOSTA itemsSource PRIMA del Rebuild
        partyList.itemsSource = partyMembers;

        // FORZA IL REBUILD COMPLETO
        partyList.Rebuild();

        // DEBUG DETTAGLIATO
        Debug.Log($"✅ PartyList configurato:");
        Debug.Log($"   - ItemsSource: {partyList.itemsSource?.Count ?? 0} elementi");
        Debug.Log($"   - FixedItemHeight: {partyList.fixedItemHeight}");
        Debug.Log($"   - MakeItem: {partyList.makeItem != null}");
        Debug.Log($"   - BindItem: {partyList.bindItem != null}");
    }

    // ===================================
    // FACTORY METHODS - UI CREATION
    // ===================================

    /// <summary>
    /// Factory method per creare un elemento UI per la lista oggetti
    /// </summary>
    /// <returns>VisualElement configurato per visualizzare un oggetto</returns>
    /// <remarks>
    /// Crea una struttura con icona e nome dell'oggetto, pronta per essere popolata con i dati
    /// </remarks>
    private VisualElement MakeItemEntry()
    {
        var entry = new VisualElement();
        entry.AddToClassList("item-entry");

        // Container principale per icona e nome
        var contentContainer = new VisualElement();
        contentContainer.AddToClassList("item-content-container");
        contentContainer.style.flexDirection = FlexDirection.Row;
        contentContainer.style.alignItems = Align.Center;

        // Icona dell'item
        var icon = new VisualElement();
        icon.AddToClassList("item-icon");
        icon.style.width = 40;
        icon.style.height = 40;
        icon.style.marginRight = 10;

        // Nome dell'item
        var nameLabel = new Label();
        nameLabel.AddToClassList("item-name");
        nameLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
        nameLabel.style.flexGrow = 1;

        // Aggiungi icona e nome al container
        contentContainer.Add(icon);
        contentContainer.Add(nameLabel);

        // Aggiungi il container all'entry
        entry.Add(contentContainer);

        return entry;
    }

    /// <summary>
    /// Factory method per creare un elemento UI per la lista party
    /// </summary>
    /// <returns>VisualElement configurato per visualizzare un membro del party</returns>
    /// <remarks>
    /// Crea una struttura complessa con icona, nome e livello del personaggio
    /// </remarks>
    private VisualElement MakePartyEntry()
    {
        Debug.Log("🔧 MakePartyEntry chiamato - creazione nuovo elemento UI");

        var entry = new VisualElement();
        entry.name = "party-entry";
        entry.AddToClassList("party-entry");

        // Layout principale
        entry.style.flexDirection = FlexDirection.Row;
        entry.style.alignItems = Align.Center;
        entry.style.paddingTop = 10f;
        entry.style.paddingBottom = 10f;
        entry.style.paddingLeft = 15f;
        entry.style.paddingRight = 15f;
        entry.style.height = 80f;
        entry.style.backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 0.3f));
        entry.style.marginBottom = 5f;
        entry.style.borderBottomWidth = 1f;
        entry.style.borderBottomColor = new StyleColor(new Color(1f, 1f, 1f, 0.1f));

        // Icona del personaggio
        var icon = new VisualElement();
        icon.name = "character-icon";
        icon.style.width = 60f;
        icon.style.height = 60f;
        icon.style.marginRight = 15f;
        icon.style.backgroundColor = new StyleColor(new Color(0.3f, 0.3f, 0.3f, 0.8f));


        // Container per dettagli
        var details = new VisualElement();
        details.name = "character-details";
        details.style.flexDirection = FlexDirection.Column;
        details.style.flexGrow = 1f;
        details.style.justifyContent = Justify.Center;

        // Nome del personaggio
        var nameLabel = new Label();
        nameLabel.name = "character-name";
        nameLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        nameLabel.style.fontSize = 16f;
        nameLabel.style.color = new StyleColor(Color.white);
        nameLabel.style.marginBottom = 5f;

        // Livello del personaggio
        var levelLabel = new Label();
        levelLabel.name = "character-level";
        levelLabel.style.fontSize = 14f;
        levelLabel.style.color = new StyleColor(new Color(0.8f, 0.8f, 0.8f, 1f));

        // Aggiungi i label al container dettagli
        details.Add(nameLabel);
        details.Add(levelLabel);

        // Aggiungi tutto all'entry
        entry.Add(icon);
        entry.Add(details);

        Debug.Log("✅ Party entry creata con successo");
        return entry;
    }

    // ===================================
    // BINDING METHODS - DATA POPULATION
    // ===================================

    /// <summary>
    /// Popola un elemento della lista oggetti con i dati specifici
    /// </summary>
    /// <param name="element">Elemento UI da popolare</param>
    /// <param name="index">Indice dell'oggetto nella lista</param>
    /// <remarks>
    /// Imposta icona, nome e applica styling basato sulla rarità
    /// </remarks>
    private void BindItemEntry(VisualElement element, int index)
    {
        if (index >= currentItems.Count || currentItems[index] == null)
            return;

        var item = currentItems[index];

        // Trova gli elementi UI
        var contentContainer = element.Q<VisualElement>(null, "item-content-container");
        var iconElement = contentContainer?.Q<VisualElement>(null, "item-icon");
        var nameLabel = contentContainer?.Q<Label>(null, "item-name");

        if (iconElement != null)
        {
            // Applica lo sfondo in base alla rarità
            ApplyRarityBackground(iconElement, item.rarity);

            // Imposta l'icona dell'item
            if (item.itemIcon != null)
            {
                iconElement.style.backgroundImage = new StyleBackground(item.itemIcon);
            }
            else
            {
                // Icona di fallback se non c'è un'immagine
                iconElement.style.backgroundImage = null;
                iconElement.style.backgroundColor = new StyleColor(Color.gray);
            }
        }

        if (nameLabel != null)
        {
            // Imposta solo il nome dell'item
            nameLabel.text = item.itemName;

            // Opzionale: colore del testo in base alla rarità
            if (rarityColors.ContainsKey(item.rarity))
            {
                nameLabel.style.color = new StyleColor(ParseHexColor(rarityColors[item.rarity]));
            }
        }
    }

    /// <summary>
    /// Popola un elemento della lista party con i dati del personaggio
    /// </summary>
    /// <param name="element">Elemento UI da popolare</param>
    /// <param name="index">Indice del personaggio nella lista</param>
    /// <remarks>
    /// Imposta nome, livello, icona e portrait del personaggio
    /// </remarks>
    private void BindPartyEntry(VisualElement element, int index)
    {
        Debug.Log($"🔧 BindPartyEntry chiamato - Index: {index}, Element: {element != null}");

        if (index < 0 || index >= partyMembers.Count)
        {
            Debug.LogWarning($"❌ Index {index} fuori range (partyMembers.Count: {partyMembers.Count})");
            return;
        }

        var characterSlot = partyMembers[index];
        Debug.Log($"🎯 Binding party entry {index}: {characterSlot}");

        // Cerca gli elementi con nomi specifici
        var nameLabel = element.Q<Label>("character-name");
        var levelLabel = element.Q<Label>("character-level");
        var icon = element.Q<VisualElement>("character-icon");

        // DEBUG: Verifica se gli elementi sono stati trovati
        Debug.Log($"🔍 Elementi trovati - NameLabel: {nameLabel != null}, LevelLabel: {levelLabel != null}, Icon: {icon != null}");

        if (nameLabel != null)
        {
            nameLabel.text = characterSlot.ToString().Replace("_", " ");
            Debug.Log($"✅ Nome impostato: {nameLabel.text}");
        }
        else
        {
            Debug.LogError("❌ nameLabel non trovato nel party entry!");
        }

        if (levelLabel != null)
        {
            var characterData = PartyManager.Instance?.GetCharacterData(characterSlot);
            levelLabel.text = $"Level {characterData?.level ?? 1}";
            Debug.Log($"✅ Livello impostato: {levelLabel.text}");
        }

        if (icon != null)
        {
            var characterData = PartyManager.Instance?.GetCharacterData(characterSlot);
            if (characterData != null && characterData.portrait != null)
            {
                icon.style.backgroundImage = new StyleBackground(characterData.portrait);
                Debug.Log($"✅ Portrait impostato per {characterSlot}");
            }
            else
            {
                icon.style.backgroundImage = null;
                icon.style.backgroundColor = new StyleColor(Color.gray);
                Debug.LogWarning($"⚠️ Nessun portrait per {characterSlot}");
            }
        }

        Debug.Log($"✅ Party entry {index} bound con successo");
    }

    // ===================================
    // SELECTION HANDLERS
    // ===================================

    /// <summary>
    /// Gestisce la selezione degli elementi nella lista oggetti
    /// </summary>
    /// <param name="selectedItems">Collection degli oggetti selezionati</param>
    /// <remarks>
    /// Estrae il primo oggetto selezionato e invoca la callback corrispondente
    /// </remarks>
    private void OnItemsSelectionChanged(IEnumerable<object> selectedItems)
    {
        var selected = selectedItems.FirstOrDefault() as InventoryItem;
        if (selected != null)
        {
            Debug.Log($"🎯 Item selezionato: {selected.itemName}");
            onItemSelected?.Invoke(selected);
        }
    }

    /// <summary>
    /// Gestisce la selezione degli elementi nella lista party
    /// </summary>
    /// <param name="selectedItems">Collection dei personaggi selezionati</param>
    /// <remarks>
    /// Estrae il primo personaggio selezionato e invoca la callback corrispondente
    /// </remarks>
    private void OnPartySelectionChanged(IEnumerable<object> selectedItems)
    {
        var selected = selectedItems.FirstOrDefault();
        if (selected != null)
        {
            var character = (CharacterSlot)selected;
            Debug.Log($"👤 Selected character: {character}");
            onPartyMemberSelected?.Invoke(character);
        }
    }

    // ===================================
    // UI STYLING METHODS
    // ===================================

    /// <summary>
    /// Applica lo stile di sfondo basato sulla rarità dell'oggetto
    /// </summary>
    /// <param name="iconElement">Elemento icona da stilizzare</param>
    /// <param name="rarity">Livello di rarità dell'oggetto</param>
    /// <remarks>
    /// Imposta colore di sfondo e bordo in base alla rarità usando il dizionario di mappatura
    /// </remarks>
    private void ApplyRarityBackground(VisualElement iconElement, ItemRarity rarity)
    {
        if (rarityColors.ContainsKey(rarity))
        {
            string backgroundColor = rarityColors[rarity];
            iconElement.style.backgroundColor = new StyleColor(ParseHexColor(backgroundColor));

            iconElement.style.borderTopWidth = 2f;
            iconElement.style.borderBottomWidth = 2f;
            iconElement.style.borderLeftWidth = 2f;
            iconElement.style.borderRightWidth = 2f;

            string borderColor = GetDarkerColor(backgroundColor);
            iconElement.style.borderTopColor = new StyleColor(ParseHexColor(borderColor));
            iconElement.style.borderBottomColor = new StyleColor(ParseHexColor(borderColor));
            iconElement.style.borderLeftColor = new StyleColor(ParseHexColor(borderColor));
            iconElement.style.borderRightColor = new StyleColor(ParseHexColor(borderColor));
        }
        else
        {
            iconElement.style.backgroundColor = new StyleColor(Color.gray);
        }
    }

    /// <summary>
    /// Converte una stringa esadecimale in Color Unity
    /// </summary>
    /// <param name="hexColor">Stringa colore in formato esadecimale (#RRGGBB)</param>
    /// <returns>Color Unity corrispondente</returns>
    private Color ParseHexColor(string hexColor)
    {
        if (ColorUtility.TryParseHtmlString(hexColor, out Color color))
        {
            return color;
        }
        return Color.gray;
    }

    /// <summary>
    /// Genera una versione più scura di un colore esadecimale
    /// </summary>
    /// <param name="hexColor">Colore originale in formato esadecimale</param>
    /// <returns>Colore più scuro in formato esadecimale</returns>
    /// <remarks>
    /// Utilizza moltiplicazione del colore per ottenere una tonalità più scura
    /// </remarks>
    private string GetDarkerColor(string hexColor)
    {
        Color color = ParseHexColor(hexColor);
        Color darkerColor = color * 0.7f;
        return "#" + ColorUtility.ToHtmlStringRGB(darkerColor);
    }

    // ===================================
    // PUBLIC INTERFACE - DATA MANAGEMENT
    // ===================================

    /// <summary>
    /// Imposta la lista degli oggetti da visualizzare
    /// </summary>
    /// <param name="items">Lista degli oggetti dell'inventario</param>
    /// <remarks>
    /// Aggiorna la sorgente dati e forza il rebuild della ListView
    /// </remarks>
    public void SetItems(List<InventoryItem> items)
    {
        currentItems = items ?? new List<InventoryItem>();
        if (itemsList != null)
        {
            itemsList.itemsSource = currentItems;
            itemsList.Rebuild();
            Debug.Log($"✅ Lista aggiornata con {currentItems.Count} items");
        }
    }

    /// <summary>
    /// Imposta la lista dei membri del party da visualizzare
    /// </summary>
    /// <param name="members">Lista degli slot dei personaggi del party</param>
    /// <remarks>
    /// Aggiorna la sorgente dati e forza il rebuild della ListView
    /// </remarks>
    public void SetPartyMembers(List<CharacterSlot> members)
    {
        partyMembers = members ?? new List<CharacterSlot>();
        if (partyList != null)
        {
            partyList.itemsSource = partyMembers;
            partyList.Rebuild();
        }
    }

    /// <summary>
    /// Ottiene l'oggetto attualmente selezionato nella lista oggetti
    /// </summary>
    /// <returns>InventoryItem selezionato o null</returns>
    public InventoryItem GetSelectedItem() => itemsList?.selectedItem as InventoryItem;

    /// <summary>
    /// Deseleziona tutti gli elementi in entrambe le liste
    /// </summary>
    public void DeselectAll()
    {
        itemsList?.SetSelection(-1);
        partyList?.SetSelection(-1);
    }

    /// <summary>
    /// Forza il rebuild di entrambe le liste
    /// </summary>
    public void RefreshLists()
    {
        itemsList?.Rebuild();
        partyList?.Rebuild();
    }

    // ===================================
    // PUBLIC INTERFACE - VISIBILITY CONTROL
    // ===================================

    /// <summary>
    /// Mostra la lista degli oggetti e nasconde la lista del party
    /// </summary>
    /// <remarks>
    /// Gestisce la visibilità di entrambe le liste e dei loro container
    /// </remarks>
    public void ShowItemsList()
    {
        if (itemsList != null)
        {
            itemsList.style.display = DisplayStyle.Flex;
        }

        var itemsContainer = root.Q<VisualElement>("items-container");
        if (itemsContainer != null)
        {
            itemsContainer.style.display = DisplayStyle.Flex;
        }

        if (partyList != null)
        {
            partyList.style.display = DisplayStyle.None;
        }

        var partyContainer = root.Q<VisualElement>("party-container");
        if (partyContainer != null)
        {
            partyContainer.style.display = DisplayStyle.None;
        }
    }

    /// <summary>
    /// Mostra la lista del party e nasconde la lista degli oggetti
    /// </summary>
    /// <remarks>
    /// Gestisce la visibilità e forza il rebuild per garantire la corretta visualizzazione
    /// </remarks>
    public void ShowPartyList()
    {
        if (itemsList != null)
        {
            itemsList.style.display = DisplayStyle.None;
        }

        var itemsContainer = root.Q<VisualElement>("items-container");
        if (itemsContainer != null)
        {
            itemsContainer.style.display = DisplayStyle.None;
        }

        if (partyList != null)
        {
            partyList.style.display = DisplayStyle.Flex;
            // FORZA IL REBUILD QUANDO LA LISTA DIVENTA VISIBILE
            partyList.Rebuild();
        }

        var partyContainer = root.Q<VisualElement>("party-container");
        if (partyContainer != null)
        {
            partyContainer.style.display = DisplayStyle.Flex;
        }

        Debug.Log("✅ Party List mostrata - Rebuild forzato");
    }

    // ===================================
    // DEBUG METHODS
    // ===================================

    /// <summary>
    /// Logga lo stato dettagliato delle ListView per debugging
    /// </summary>
    public void DebugListViewState()
    {
        Debug.Log("=== LISTVIEW DEBUG ===");
        Debug.Log($"ItemsList: {itemsList != null}");
        Debug.Log($"PartyList: {partyList != null}");

        if (partyList != null)
        {
            Debug.Log($"PartyList itemsSource: {partyList.itemsSource != null}");
            Debug.Log($"PartyList item count: {partyList.itemsSource?.Count ?? 0}");
            Debug.Log($"PartyList visible: {partyList.style.display == DisplayStyle.Flex}");

            // Verifica gli elementi nella lista
            if (partyList.itemsSource != null)
            {
                foreach (var item in partyList.itemsSource)
                {
                    Debug.Log($"   - Party item: {item}");
                }
            }
        }
    }

    /// <summary>
    /// Testa la visibilità della lista party
    /// </summary>
    /// <remarks>
    /// Metodo ContextMenu per testing nell'editor
    /// </remarks>
    [ContextMenu("Test Party List Visibility")]
    public void TestPartyListVisibility()
    {
        var root = GameObject.FindAnyObjectByType<UIDocument>()?.rootVisualElement;
        if (root == null) return;

        var partyList = root.Q<ListView>("party-list");
        if (partyList != null)
        {
            Debug.Log($"=== PARTY LIST VISIBILITY TEST ===");
            Debug.Log($"Display: {partyList.style.display}");
            Debug.Log($"Visibility: {partyList.style.visibility}");
            Debug.Log($"Opacity: {partyList.style.opacity}");
            Debug.Log($"Height: {partyList.resolvedStyle.height}");
            Debug.Log($"Items Source Count: {partyList.itemsSource?.Count ?? 0}");

            // Forza la visualizzazione
            partyList.style.display = DisplayStyle.Flex;
            partyList.style.height = Length.Percent(100);
            partyList.Rebuild();
        }
    }

    /// <summary>
    /// Testa la creazione degli elementi della lista party
    /// </summary>
    /// <remarks>
    /// Metodo ContextMenu per testing nell'editor
    /// </remarks>
    [ContextMenu("Test Party List Creation")]
    public void TestPartyListCreation()
    {
        Debug.Log("=== TEST PARTY LIST CREATION ===");

        if (partyList == null)
        {
            Debug.LogError("❌ PartyList è null!");
            return;
        }

        // Test manuale della creazione elementi
        var testElement = MakePartyEntry();
        Debug.Log($"✅ Test element creato: {testElement != null}");

        // Forza il refresh completo
        partyList.Rebuild();

        Debug.Log($"📊 PartyList dopo rebuild:");
        Debug.Log($"   - Child count: {partyList.childCount}");
        Debug.Log($"   - Items source: {partyList.itemsSource?.Count ?? 0}");
        Debug.Log($"   - Resolved height: {partyList.resolvedStyle.height}");
    }

    /// <summary>
    /// Debugga la struttura completa della UI
    /// </summary>
    /// <remarks>
    /// Analizza tutti gli elementi chiave della struttura UI
    /// </remarks>
    [ContextMenu("Debug UI Structure")]
    public void DebugUIStructure()
    {
        var root = GameObject.FindAnyObjectByType<UIDocument>()?.rootVisualElement;
        if (root == null)
        {
            Debug.LogError("❌ Root UI non trovato");
            return;
        }

        Debug.Log("=== UI STRUCTURE DEBUG ===");

        var partyContainer = root.Q<VisualElement>("party-container");
        var partyList = root.Q<ListView>("party-list");
        var itemsContainer = root.Q<VisualElement>("items-container");
        var itemsList = root.Q<ListView>("items-list");

        Debug.Log($"Party Container: {partyContainer != null} - Display: {partyContainer?.style.display}");
        Debug.Log($"Party List: {partyList != null} - Display: {partyList?.style.display}");
        Debug.Log($"Items Container: {itemsContainer != null} - Display: {itemsContainer?.style.display}");
        Debug.Log($"Items List: {itemsList != null} - Display: {itemsList?.style.display}");

        if (partyList != null)
        {
            Debug.Log($"Party List child count: {partyList.childCount}");
            Debug.Log($"Party List resolved height: {partyList.resolvedStyle.height}");
        }
    }
}