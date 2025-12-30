// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/InventoryUIComponent/InventoryTabManager.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UIElements;
using System;

/// <summary>
/// Enumerazione che definisce le schede disponibili nell'interfaccia inventario
/// </summary>
public enum InventoryTab { Weapons, Armor, Potions, Misc, Collectibles, Party }

/// <summary>
/// Manager per la gestione delle schede di navigazione dell'inventario.
/// Responsabile della configurazione, selezione e aggiornamento visivo delle schede.
/// </summary>
/// <remarks>
/// Implementa pattern observer per notificare i cambiamenti di scheda agli altri componenti.
/// Gestisce 6 schede principali con stili visivi distinti per lo stato attivo/inattivo.
/// </remarks>
public class InventoryTabManager
{
    // ===================================
    // PRIVATE FIELDS
    // ===================================

    private VisualElement root;                            // Elemento radice della UI inventario
    private Action<InventoryTab> onTabChanged;            // Callback per notificare cambiamenti di scheda
    private Button[] tabButtons;                          // Array dei pulsanti delle schede
    private InventoryTab currentTab = InventoryTab.Weapons; // Scheda attualmente selezionata

    // ===================================
    // CONSTRUCTOR
    // ===================================

    /// <summary>
    /// Costruttore principale che inizializza il manager con le dipendenze necessarie
    /// </summary>
    /// <param name="root">Elemento radice della UI inventario</param>
    /// <param name="onTabChanged">Callback chiamata quando cambia la scheda selezionata</param>
    public InventoryTabManager(VisualElement root, Action<InventoryTab> onTabChanged)
    {
        this.root = root;
        this.onTabChanged = onTabChanged;
        InitializeTabButtons();
    }

    // ===================================
    // INITIALIZATION METHODS
    // ===================================

    /// <summary>
    /// Inizializza i riferimenti ai pulsanti delle schede dalla gerarchia UI
    /// </summary>
    /// <remarks>
    /// Mappa ogni elemento button dal nome specifico all'array interno
    /// </remarks>
    private void InitializeTabButtons()
    {
        tabButtons = new Button[]
        {
            root.Q<Button>("weapons-tab"),        // Indice 0 - Weapons
            root.Q<Button>("armor-tab"),          // Indice 1 - Armor
            root.Q<Button>("potions-tab"),        // Indice 2 - Potions
            root.Q<Button>("misc-tab"),           // Indice 3 - Misc
            root.Q<Button>("collectibles-tab"),   // Indice 4 - Collectibles
            root.Q<Button>("party-tab")           // Indice 5 - Party
        };
    }

    /// <summary>
    /// Configura i listener degli eventi per tutti i pulsanti delle schede
    /// </summary>
    /// <remarks>
    /// Associa l'evento clicked di ogni pulsante al metodo di gestione appropriato
    /// </remarks>
    public void SetupTabButtons()
    {
        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (tabButtons[i] != null)
            {
                int tabIndex = i; // Cattura l'indice per la closure
                tabButtons[i].clicked += () => OnTabClicked(tabIndex);
            }
        }
    }

    // ===================================
    // TAB SELECTION HANDLERS
    // ===================================

    /// <summary>
    /// Gestisce il click su una scheda specifica
    /// </summary>
    /// <param name="tabIndex">Indice della scheda cliccata</param>
    /// <remarks>
    /// Aggiorna lo stato interno, l'aspetto visivo e notifica i listener del cambiamento
    /// </remarks>
    private void OnTabClicked(int tabIndex)
    {
        currentTab = (InventoryTab)tabIndex;
        Debug.Log($"🔘 Tab cliccato: {currentTab}");

        UpdateTabVisuals();
        onTabChanged?.Invoke(currentTab);
    }

    /// <summary>
    /// Cambia programmaticamente la scheda attiva
    /// </summary>
    /// <param name="tab">Scheda da attivare</param>
    /// <remarks>
    /// Utile per navigazione da codice o reset dello stato UI
    /// </remarks>
    public void SwitchToTab(InventoryTab tab)
    {
        currentTab = tab;
        UpdateTabVisuals();
        onTabChanged?.Invoke(currentTab);
    }

    // ===================================
    // VISUAL MANAGEMENT METHODS
    // ===================================

    /// <summary>
    /// Aggiorna l'aspetto visivo delle schede in base allo stato attivo/inattivo
    /// </summary>
    /// <remarks>
    /// Applica/rimuove la classe CSS 'active' ai pulsanti delle schede
    /// </remarks>
    private void UpdateTabVisuals()
    {
        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (tabButtons[i] != null)
            {
                if (i == (int)currentTab)
                    tabButtons[i].AddToClassList("active");
                else
                    tabButtons[i].RemoveFromClassList("active");
            }
        }
    }

    // ===================================
    // PUBLIC INTERFACE
    // ===================================

    /// <summary>
    /// Restituisce la scheda attualmente selezionata
    /// </summary>
    /// <returns>Enumerazione InventoryTab della scheda corrente</returns>
    public InventoryTab GetCurrentTab() => currentTab;

    /// <summary>
    /// Verifica se una specifica scheda è attualmente attiva
    /// </summary>
    /// <param name="tab">Scheda da verificare</param>
    /// <returns>True se la scheda è attiva, False altrimenti</returns>
    public bool IsTabActive(InventoryTab tab) => currentTab == tab;

    /// <summary>
    /// Resetta la selezione alla scheda predefinita (Weapons)
    /// </summary>
    /// <remarks>
    /// Utile per inizializzazione o reset dell'interfaccia
    /// </remarks>
    public void ResetToDefault()
    {
        currentTab = InventoryTab.Weapons;
        UpdateTabVisuals();
    }

    // ===================================
    // DEBUG & VALIDATION METHODS
    // ===================================

    /// <summary>
    /// Valida lo stato dei pulsanti delle schede
    /// </summary>
    /// <returns>True se tutti i pulsanti sono stati trovati correttamente</returns>
    public bool ValidateTabButtons()
    {
        bool allValid = true;
        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (tabButtons[i] == null)
            {
                Debug.LogError($"❌ Tab button {(InventoryTab)i} non trovato!");
                allValid = false;
            }
        }

        if (allValid)
            Debug.Log("✅ Tutti i tab buttons trovati correttamente");

        return allValid;
    }

    /// <summary>
    /// Debugga lo stato corrente del manager delle schede
    /// </summary>
    public void DebugTabState()
    {
        Debug.Log($"=== INVENTORY TAB MANAGER DEBUG ===");
        Debug.Log($"Current Tab: {currentTab}");
        Debug.Log($"Tab Buttons Count: {tabButtons.Length}");
        Debug.Log($"OnTabChanged Subscribers: {onTabChanged?.GetInvocationList()?.Length ?? 0}");

        for (int i = 0; i < tabButtons.Length; i++)
        {
            string status = tabButtons[i] != null ? "✅ Presente" : "❌ Mancante";
            string active = (tabButtons[i] != null && i == (int)currentTab) ? " ACTIVE" : "";
            Debug.Log($"  {(InventoryTab)i}: {status}{active}");
        }
    }
}