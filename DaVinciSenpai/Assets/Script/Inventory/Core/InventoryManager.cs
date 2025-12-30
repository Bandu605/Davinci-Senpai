// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/InventoryManager.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

/// <summary>
/// Gestore centrale del sistema di inventario che coordina l'interfaccia utente (UI Toolkit),
/// lo stato degli oggetti raccolti e l'interazione con gli altri sistemi di gioco.
/// Implementa pattern di gestione stato con sincronizzazione tra UI, input e gameplay systems.
/// </summary>
/// <remarks>
/// Responsabilità:
/// - Gestione apertura/chiusura UI inventario
/// - Sincronizzazione con PlayerInventory per visualizzazione oggetti
/// - Coordinamento blocco/sblocco sistemi di gameplay durante l'interazione
/// - Integrazione con InputSystem per controlli da tastiera
/// </remarks>
public class InventoryManager : MonoBehaviour
{
    [Header("UI Toolkit References")]
    public UIDocument inventoryDocument;       // Documento UI Toolkit principale
    public PanelSettings panelSettings;        // Impostazioni rendering pannello UI

    [Header("Style Sheet")]
    public StyleSheet inventoryStyleSheet;     // Foglio di stile per la UI dell'inventario

    [Header("System References")]
    [SerializeField] private InputSystem inputSystem;  // Sistema input per gestione hotkey

    // Private UI elements
    private VisualElement root;                // Elemento radice della UI
    private VisualElement inventoryContainer;  // Container principale degli oggetti
    private Button closeButton;                // Pulsante chiusura manuale
    private Label titleLabel;                  // Etichetta titolo inventario

    // State
    public bool IsInventoryOpen { get; private set; }  // Flag stato aperto/chiuso
    private MovementSystem movementSystem;     // Sistema movimento per blocco durante apertura
    private CameraSystem cameraSystem;         // Sistema camera per gestione cursore

    // Data
    private List<InventoryItem> currentItems = new List<InventoryItem>();  // Cache locale oggetti

    /// <summary>
    /// Inizializza i sistemi referenziati e prepara la UI nascosta.
    /// Chiamato automaticamente da Unity all'avvio.
    /// </summary>
    private void Start()
    {
        Debug.Log("🎮 InventoryManager Start chiamato");

        InitializeSystems();
        InitializeUI();

        if (root != null)
        {
            root.style.display = DisplayStyle.None;
            Debug.Log("✅ Inventario nascosto all'avvio");
        }
    }

    /// <summary>
    /// Ricerca e memorizza i riferimenti ai sistemi dipendenti tramite FindAnyObjectByType.
    /// Logga errori critici in caso di sistemi mancanti.
    /// </summary>
    private void InitializeSystems()
    {
        if (inputSystem == null)
            inputSystem = FindAnyObjectByType<InputSystem>();

        movementSystem = FindAnyObjectByType<MovementSystem>();
        cameraSystem = FindAnyObjectByType<CameraSystem>();

        if (inputSystem == null)
            Debug.LogError("❌ InputSystem non trovato!");
        else
            Debug.Log("✅ InputSystem trovato");

        if (movementSystem == null)
            Debug.LogError("❌ MovementSystem non trovato!");

        if (cameraSystem == null)
            Debug.LogError("❌ CameraSystem non trovato!");
    }

    /// <summary>
    /// Configura la gerarchia UI Toolkit, associa gli elementi visivi e applica lo stylesheet.
    /// Imposta i listener degli eventi sui componenti interattivi.
    /// </summary>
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

        Debug.Log("✅ UIDocument inizializzato correttamente");

        // Setup UI elements
        inventoryContainer = root.Q<VisualElement>("inventory-container");
        closeButton = root.Q<Button>("close-button");
        titleLabel = root.Q<Label>("title-label");

        if (inventoryContainer == null)
        {
            Debug.LogError("❌ inventory-container non trovato!");
            return;
        }

        if (closeButton != null)
        {
            closeButton.clicked += CloseInventory;
            Debug.Log("✅ Close button configurato");
        }
        else
        {
            Debug.LogWarning("⚠️ close-button non trovato");
        }

        if (inventoryStyleSheet != null)
        {
            root.styleSheets.Add(inventoryStyleSheet);
            Debug.Log("✅ Stylesheet applicato: " + inventoryStyleSheet.name);
        }
        else
        {
            Debug.LogWarning("⚠️ Stylesheet non assegnato");
        }

        Debug.Log("✅ UI completamente inizializzata");
    }

    /// <summary>
    /// Sottoscrive gli eventi del sistema input quando il componente viene abilitato.
    /// Garantisce la risposta ai comandi da tastiera.
    /// </summary>
    private void OnEnable()
    {
        Debug.Log("🔔 InventoryManager abilitato");

        if (inputSystem != null)
        {
            inputSystem.OnInventoryToggled += ToggleInventory;
            Debug.Log("✅ Sottoscritto a OnInventoryToggled");
        }
        else
        {
            Debug.LogError("❌ InputSystem non disponibile per la sottoscrizione");
        }
    }

    /// <summary>
    /// Rimuove le sottoscrizioni agli eventi quando il componente viene disabilitato.
    /// Previene memory leak e chiamate su oggetti non più validi.
    /// </summary>
    private void OnDisable()
    {
        Debug.Log("🔕 InventoryManager disabilitato");

        if (inputSystem != null)
        {
            inputSystem.OnInventoryToggled -= ToggleInventory;
            Debug.Log("✅ Desottoscritto da OnInventoryToggled");
        }
    }

    /// <summary>
    /// Metodo principale per alternare lo stato aperto/chiuso dell'inventario.
    /// Implementa un meccanismo di blocco preventivo quando è attivo un dialogo.
    /// </summary>
    /// <remarks>
    /// Controllo prioritario: se DialogueManager.IsDialogueActive è true, l'inventario
    /// non può aprirsi in nessun caso, garantendo che la narrativa abbia la precedenza.
    /// </remarks>
    public void ToggleInventory()
    {
        Debug.Log($"🔄 ToggleInventory chiamato. Stato attuale: {IsInventoryOpen}");

        // 🔥 BLOCCAGGIO COMPLETO: Se c'è un dialogo attivo, NON aprire l'inventario
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
        {
            Debug.Log("❌ INVENTARIO BLOCCATO - Dialogo attivo in corso");
            return;
        }

        if (root == null)
        {
            Debug.LogError("❌ Root UI non inizializzata!");
            InitializeUI();
            if (root == null) return;
        }

        IsInventoryOpen = !IsInventoryOpen;

        if (IsInventoryOpen)
        {
            OpenInventory();
        }
        else
        {
            CloseInventory();
        }

        Debug.Log($"📦 Inventario {(IsInventoryOpen ? "APERTO" : "CHIUSO")}");
    }

    /// <summary>
    /// Visualizza l'interfaccia inventario, blocca i sistemi di gameplay e aggiorna i contenuti.
    /// Gestito con try-catch per prevenire crash UI.
    /// </summary>
    private void OpenInventory()
    {
        try
        {
            if (root == null) return;

            root.style.display = DisplayStyle.Flex;
            LockGameplaySystems(true);
            RefreshInventoryUI();
            Debug.Log("🚀 Inventario aperto con successo");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Errore nell'apertura inventario: {e.Message}");
        }
    }

    /// <summary>
    /// Nasconde l'interfaccia inventario e ripristina i sistemi di gameplay.
    /// Gestito con try-catch per garantire lo sblocco anche in caso di errori.
    /// </summary>
    private void CloseInventory()
    {
        try
        {
            if (root != null)
            {
                root.style.display = DisplayStyle.None;
            }
            LockGameplaySystems(false);
            Debug.Log("🚪 Inventario chiuso con successo");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Errore nella chiusura inventario: {e.Message}");
        }
    }

    /// <summary>
    /// Aggiorna il contenuto visualizzato nell'inventario recuperando i dati da PlayerInventory.
    /// Chiama UpdateItemsDisplay per la ricostruzione degli elementi UI.
    /// </summary>
    private void RefreshInventoryUI()
    {
        Debug.Log("🔄 Aggiornamento UI inventario...");

        if (PlayerInventory.Instance != null)
        {
            Debug.Log($"📊 Oggetti in inventario: {PlayerInventory.Instance.items.Count}");

            // Aggiorna la visualizzazione degli oggetti
            UpdateItemsDisplay();
        }
        else
        {
            Debug.LogWarning("⚠️ PlayerInventory.Instance non trovato");
        }
    }

    /// <summary>
    /// Ricostruisce dinamicamente la lista degli oggetti nell'inventario.
    /// Crea elementi VisualElement per ogni InventoryItem o mostra un messaggio di vuoto.
    /// </summary>
    private void UpdateItemsDisplay()
    {
        if (inventoryContainer == null) return;

        // Pulisci il container
        inventoryContainer.Clear();

        if (PlayerInventory.Instance != null && PlayerInventory.Instance.items.Count > 0)
        {
            foreach (var item in PlayerInventory.Instance.items)
            {
                var itemElement = CreateItemElement(item);
                inventoryContainer.Add(itemElement);
            }
        }
        else
        {
            var emptyLabel = new Label("Nessun oggetto nell'inventario");
            emptyLabel.AddToClassList("empty-label");
            inventoryContainer.Add(emptyLabel);
        }
    }

    /// <summary>
    /// Factory method che crea un elemento UI per rappresentare un InventoryItem.
    /// Utilizza classi CSS per il styling consistente.
    /// </summary>
    /// <param name="item">Dati dell'oggetto da visualizzare</param>
    /// <returns>VisualElement configurato con nome e ID dell'oggetto</returns>
    private VisualElement CreateItemElement(InventoryItem item)
    {
        var itemElement = new VisualElement();
        itemElement.AddToClassList("item-element");

        var nameLabel = new Label(item.itemName);
        nameLabel.AddToClassList("item-name");

        var idLabel = new Label($"ID: {item.itemID}");
        idLabel.AddToClassList("item-id");

        itemElement.Add(nameLabel);
        itemElement.Add(idLabel);

        return itemElement;
    }

    /// <summary>
    /// Coordina il blocco/sblocco dei sistemi di gameplay durante l'interazione con l'inventario.
    /// Priorità: InputSystem > MovementSystem > CameraSystem.
    /// </summary>
    /// <param name="locked">True per bloccare i sistemi, False per sbloccarli</param>
    private void LockGameplaySystems(bool locked)
    {
        Debug.Log($"🔒 Lock sistemi di gioco: {locked}");

        // BLOCCA INPUT SYSTEM PER PRIMO - Questo è fondamentale!
        if (inputSystem != null)
        {
            inputSystem.LockInput(locked);
            Debug.Log($"{(locked ? "🔒" : "🔓")} InputSystem");
        }

        if (movementSystem != null)
        {
            movementSystem.SetExternalMovementLock(locked);
            Debug.Log($"{(locked ? "🔒" : "🔓")} MovementSystem");
        }

        if (cameraSystem != null)
        {
            cameraSystem.LockCursor(!locked);
            Debug.Log($"{(locked ? "🔒" : "🔓")} CameraSystem - Cursor: {!locked}");
        }
    }

    /// <summary>
    /// Imposta forzatamente lo stato dell'inventario (aperto/chiuso) con controllo di validità.
    /// Rispetta il blocco per dialoghi attivi anche quando chiamato esternamente.
    /// </summary>
    /// <param name="open">True per aprire, False per chiudere</param>
    public void SetInventoryState(bool open)
    {
        // 🔥 Aggiungi controllo anche qui per sicurezza
        if (open && DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
        {
            Debug.Log("❌ Impossibile aprire inventario - dialogo attivo");
            return;
        }

        if (open != IsInventoryOpen)
        {
            ToggleInventory();
        }
    }

    /// <summary>
    /// Forza l'apertura dell'inventario dall'Editor tramite ContextMenu.
    /// Utile per debugging durante lo sviluppo.
    /// </summary>
    [ContextMenu("Force Open Inventory")]
    public void ForceOpenInventory()
    {
        Debug.Log("🛠️ Forzatura apertura inventario da ContextMenu");

        // 🔥 Anche il force open rispetta il blocco dei dialoghi
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
        {
            Debug.Log("❌ Forzatura BLOCCATA - dialogo attivo");
            return;
        }

        if (!IsInventoryOpen)
        {
            ToggleInventory();
        }
    }

    /// <summary>
    /// Forza la chiusura dell'inventario dall'Editor tramite ContextMenu.
    /// Utile per debugging durante lo sviluppo.
    /// </summary>
    [ContextMenu("Force Close Inventory")]
    public void ForceCloseInventory()
    {
        Debug.Log("🛠️ Forzatura chiusura inventario da ContextMenu");
        if (IsInventoryOpen)
        {
            ToggleInventory();
        }
    }

    /// <summary>
    /// Logga informazioni di debug complete sullo stato corrente del sistema inventario.
    /// Include riferimenti a sistemi dipendenti e stato del dialogo.
    /// </summary>
    [ContextMenu("Debug Inventory State")]
    public void DebugInventoryState()
    {
        Debug.Log($"=== INVENTORY DEBUG ===");
        Debug.Log($"IsInventoryOpen: {IsInventoryOpen}");
        Debug.Log($"Root UI: {root != null}");
        Debug.Log($"InputSystem: {inputSystem != null}");
        Debug.Log($"MovementSystem: {movementSystem != null}");
        Debug.Log($"CameraSystem: {cameraSystem != null}");

        // 🔥 Aggiungi info sui dialoghi
        bool isDialogueActive = DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive;
        Debug.Log($"Dialogo attivo: {isDialogueActive}");
        Debug.Log($"Può aprire inventario: {!isDialogueActive}");

        if (PlayerInventory.Instance != null)
        {
            Debug.Log($"PlayerInventory Items: {PlayerInventory.Instance.items.Count}");
        }
        else
        {
            Debug.LogError("PlayerInventory.Instance è NULL!");
        }
    }
}