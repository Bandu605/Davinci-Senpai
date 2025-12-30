// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/InventoryUIComponent/InventoryUIDataLoader.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// Classe responsabile del caricamento e filtro dei dati per l'interfaccia inventario.
/// Gestisce sia i dati reali dal PlayerInventory che i dati di test per lo sviluppo.
/// </summary>
/// <remarks>
/// Implementa strategie di caricamento differenziate per ogni tab dell'inventario,
/// utilizzando il sistema di classificazione ItemIDSystem per il filtraggio intelligente.
/// Supporta fallback a dati di test quando il sistema reale non è disponibile.
/// </remarks>
public class InventoryUIDataLoader
{
    // ===================================
    // PRIVATE FIELDS
    // ===================================

    private List<InventoryItem> testItems = new List<InventoryItem>();    // Cache di items di test per sviluppo

    // ===================================
    // TEST DATA MANAGEMENT
    // ===================================

    /// <summary>
    /// Carica e inizializza gli items di test per utilizzo durante lo sviluppo
    /// </summary>
    /// <remarks>
    /// Crea un set completo di items con statistiche semplificate e categorie diverse.
    /// Utilizzato quando PlayerInventory non è disponibile o per debugging.
    /// </remarks>
    public void LoadTestData()
    {
        if (testItems.Count == 0)
        {
            Debug.Log("🎁 Creazione items di test con statistiche semplificate...");
            Sprite testIcon = Resources.Load<Sprite>("Items/Icons/test_icon");

            // CORRETTO: Usa solo 5 statistiche + rarity
            testItems.Add(new InventoryItem("Spada Leggendaria", 2101, testIcon, "Una spada potente forgia antica",
                50, 10, 15, 0, 5, ItemRarity.Rare));

            testItems.Add(new InventoryItem("Bastone Magico", 2205, testIcon, "Bastone incantato con rune arcane",
                0, 5, 0, 20, 8, ItemRarity.Rare));

            testItems.Add(new InventoryItem("Armatura di Ferro", 1201, testIcon, "Protezione solida e affidabile",
                100, -5, 0, 0, 0, ItemRarity.Common));

            testItems.Add(new InventoryItem("Mantello del Mago", 1103, testIcon, "Mantello imbevuto di magia antica",
                30, 10, 0, 15, 5, ItemRarity.Uncommon));

            testItems.Add(new InventoryItem("Scudo del Cavaliere", 3101, testIcon, "Scudo pesante con stemma reale",
                80, -3, 0, 0, 0, ItemRarity.Common));

            // Consumabili
            testItems.Add(new InventoryItem("Pozione di Vita", 4201, testIcon, "Rigenera la salute istantaneamente", 150));
            testItems.Add(new InventoryItem("Pane Fresco", 4105, testIcon, "Ristora le forze del viaggiatore", 50));

            // Collezionabili (Blueprints)
            testItems.Add(new InventoryItem("Blueprint Spada del Sole", 5101, testIcon, "Progetto per forgiatura della Spada del Sole"));
            testItems.Add(new InventoryItem("Blueprint Armatura Drago", 5150, testIcon, "Progetto armatura in scaglie di drago"));

            // Collezionabili (Dipinti)
            testItems.Add(new InventoryItem("Ritratto di Leonardo", 5201, testIcon, "Dipinto raro del maestro"));
            testItems.Add(new InventoryItem("Paesaggio Toscano", 5215, testIcon, "Scena pittorica della campagna"));
            testItems.Add(new InventoryItem("Studio Anatomico", 5230, testIcon, "Disegno anatomico dettagliato"));

            Debug.Log($"🎁 Creati {testItems.Count} items di test con statistiche semplificate");
        }
    }

    // ===================================
    // MAIN DATA LOADING METHODS
    // ===================================

    /// <summary>
    /// Carica i dati appropriati per una specifica tab dell'inventario
    /// </summary>
    /// <param name="tab">Tab dell'inventario da caricare</param>
    /// <param name="listViewManager">Manager della ListView da aggiornare con i dati</param>
    /// <remarks>
    /// Gestisce separatamente il tab Party che richiede una logica speciale.
    /// Delegato per caricamento specifico degli oggetti collezionabili.
    /// </remarks>
    public void LoadTabData(InventoryTab tab, InventoryListViewManager listViewManager)
    {
        Debug.Log($"📦 Caricamento items REALI per tab: {tab}");

        if (tab == InventoryTab.Party)
        {
            // Per il tab Party, non carichiamo items ma lasciamo che il PartyManager gestisca i personaggi
            listViewManager.SetItems(new List<InventoryItem>());
            listViewManager.ShowPartyList();
        }
        else if (tab == InventoryTab.Collectibles)
        {
            LoadCollectiblesData(listViewManager);
        }
        else
        {
            List<InventoryItem> items = GetItemsForTab(tab, GetSourceItems());
            listViewManager.SetItems(items);
            listViewManager.ShowItemsList();
        }
    }

    /// <summary>
    /// Carica dati specifici per la tab Collezionabili
    /// </summary>
    /// <param name="listViewManager">Manager della ListView da aggiornare</param>
    /// <remarks>
    /// Metodo specializzato per il caricamento degli oggetti da collezione.
    /// Utilizza filtri specifici per la categoria "Collectible".
    /// </remarks>
    public void LoadCollectiblesData(InventoryListViewManager listViewManager)
    {
        Debug.Log("🏆 Caricamento collezionabili REALI...");

        List<InventoryItem> collectibles;
        if (PlayerInventory.Instance != null)
        {
            collectibles = PlayerInventory.Instance.items.FindAll(item =>
                item != null && ItemIDSystem.GetCategoryName(item.itemID) == "Collectible");

            Debug.Log($"🏆 Caricati {collectibles.Count} collezionabili REALI da PlayerInventory");
        }
        else
        {
            Debug.LogError("❌ PlayerInventory.Instance non disponibile!");
            collectibles = new List<InventoryItem>();
        }

        listViewManager.SetItems(collectibles);
        listViewManager.ShowItemsList();
    }

    // ===================================
    // DATA SOURCE MANAGEMENT
    // ===================================

    /// <summary>
    /// Ottiene la sorgente dati primaria per il caricamento degli items
    /// </summary>
    /// <returns>Lista di InventoryItem dal sistema reale o dati di test</returns>
    /// <remarks>
    /// Implementa fallback automatico ai dati di test quando il sistema reale non è disponibile
    /// </remarks>
    private List<InventoryItem> GetSourceItems()
    {
        if (PlayerInventory.Instance != null)
        {
            return PlayerInventory.Instance.items;
        }
        else
        {
            Debug.LogWarning("⚠️ PlayerInventory.Instance non trovato - usando test items");
            return testItems;
        }
    }

    // ===================================
    // DATA FILTERING METHODS
    // ===================================

    /// <summary>
    /// Filtra gli items in base alla tab selezionata
    /// </summary>
    /// <param name="tab">Tab dell'inventario per cui filtrare</param>
    /// <param name="sourceItems">Lista sorgente degli items</param>
    /// <returns>Lista filtrata di InventoryItem per la tab specificata</returns>
    /// <remarks>
    /// Utilizza ItemIDSystem per la classificazione intelligente degli oggetti.
    /// Ogni tab applica filtri specifici basati su categoria e slot equipaggiamento.
    /// </remarks>
    private List<InventoryItem> GetItemsForTab(InventoryTab tab, List<InventoryItem> sourceItems)
    {
        if (sourceItems == null || sourceItems.Count == 0)
        {
            Debug.LogWarning("⚠️ Nessun item nella lista sorgente!");
            return new List<InventoryItem>();
        }

        // DEBUG: Mostra tutti gli items disponibili
        Debug.Log($"📦 Items disponibili per tab {tab}: {sourceItems.Count}");
        foreach (var item in sourceItems)
        {
            if (item != null)
            {
                Debug.Log($"   - {item.itemName} (ID: {item.itemID}, Cat: {ItemIDSystem.GetCategoryName(item.itemID)}, Slot: {ItemIDSystem.GetEquipmentSlot(item.itemID)})");
            }
        }

        var filteredItems = tab switch
        {
            InventoryTab.Weapons => sourceItems.FindAll(item =>
                item != null && ItemIDSystem.GetEquipmentSlot(item.itemID) == EquipmentSlot.Weapon),

            InventoryTab.Armor => sourceItems.FindAll(item =>
                item != null && (ItemIDSystem.GetEquipmentSlot(item.itemID) == EquipmentSlot.Armor ||
                                ItemIDSystem.GetEquipmentSlot(item.itemID) == EquipmentSlot.Shield)),

            InventoryTab.Potions => sourceItems.FindAll(item =>
                item != null && ItemIDSystem.GetCategoryName(item.itemID) == "Consumable"),

            InventoryTab.Misc => sourceItems.FindAll(item =>
                item != null && ItemIDSystem.GetEquipmentSlot(item.itemID) == EquipmentSlot.None &&
                ItemIDSystem.GetCategoryName(item.itemID) != "Consumable" &&
                ItemIDSystem.GetCategoryName(item.itemID) != "Collectible"),

            InventoryTab.Collectibles => sourceItems.FindAll(item =>
                item != null && ItemIDSystem.GetCategoryName(item.itemID) == "Collectible"),

            _ => sourceItems.Where(item => item != null).ToList()
        };

        Debug.Log($"✅ Filtro tab {tab}: {filteredItems.Count} items");
        return filteredItems;
    }

    // ===================================
    // DEBUG & UTILITY METHODS
    // ===================================

    /// <summary>
    /// Logga informazioni dettagliate sugli items di test
    /// </summary>
    /// <remarks>
    /// Utile per debugging durante lo sviluppo e verifica dei dati disponibili
    /// </remarks>
    public void DebugTestItems()
    {
        Debug.Log("🧪 Debug Test Items:");
        foreach (var item in testItems)
        {
            if (item != null)
            {
                Debug.Log($"- {item.itemName} (ID: {item.itemID}, Cat: {ItemIDSystem.GetCategoryName(item.itemID)})");
            }
        }
    }

    /// <summary>
    /// Verifica la disponibilità dei dati reali
    /// </summary>
    /// <returns>True se PlayerInventory è disponibile, False altrimenti</returns>
    public bool HasRealData()
    {
        return PlayerInventory.Instance != null;
    }

    /// <summary>
    /// Ottiene il conteggio totale degli items disponibili per una specifica tab
    /// </summary>
    /// <param name="tab">Tab da verificare</param>
    /// <returns>Numero di items disponibili per la tab specificata</returns>
    public int GetItemCountForTab(InventoryTab tab)
    {
        List<InventoryItem> items = GetItemsForTab(tab, GetSourceItems());
        return items?.Count ?? 0;
    }

    /// <summary>
    /// Resetta i dati di test (utile per testing e debugging)
    /// </summary>
    public void ResetTestData()
    {
        testItems.Clear();
        Debug.Log("🔄 Dati di test resettati");
    }

    /// <summary>
    /// Valida l'integrità dei dati caricati
    /// </summary>
    /// <returns>True se i dati sono validi, False altrimenti</returns>
    /// <remarks>
    /// Verifica la presenza di dati duplicati, ID validi e strutture dati corrette
    /// </remarks>
    public bool ValidateData()
    {
        var sourceItems = GetSourceItems();

        if (sourceItems == null)
        {
            Debug.LogError("❌ Sorgente dati nulla!");
            return false;
        }

        // Verifica duplicati
        var duplicateIDs = sourceItems
            .Where(item => item != null)
            .GroupBy(item => item.itemID)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicateIDs.Any())
        {
            Debug.LogError($"❌ Trovati ID duplicati: {string.Join(", ", duplicateIDs)}");
            return false;
        }

        // Verifica ID validi
        foreach (var item in sourceItems)
        {
            if (item != null && !ItemIDSystem.IsValidItemID(item.itemID))
            {
                Debug.LogError($"❌ ID non valido: {item.itemID} per item {item.itemName}");
                return false;
            }
        }

        Debug.Log("✅ Validazione dati completata con successo");
        return true;
    }
}