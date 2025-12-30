// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/CharacterSlotComponent.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Componente UI per la rappresentazione visuale di uno slot personaggio nell'inventario.
/// Gestisce la visualizzazione di portrait, nome, livello e stato di selezione di un personaggio.
/// </summary>
/// <remarks>
/// Questo componente funge da view per i dati del personaggio, separando la logica di presentazione
/// dalla logica di gestione del party. Supporta configurazione dinamica e gestione dello stato di selezione.
/// </remarks>
public class CharacterSlotComponent : MonoBehaviour
{
    // ===================================
    // SERIALIZED FIELDS - CHARACTER CONFIGURATION
    // ===================================

    [FormerlySerializedAs("CharacterSlot")]
    [FormerlySerializedAs("CharacterSlots")]
    [Header("Character Configuration")]
    [Tooltip("Slot identificativo del personaggio nel sistema di gestione party")]
    public CharacterSlot characterSlot;

    [Tooltip("Nome visualizzato del personaggio")]
    public string characterName;

    // ===================================
    // SERIALIZED FIELDS - UI REFERENCES
    // ===================================

    [Header("UI References")]
    [Tooltip("Componente Image per il portrait del personaggio")]
    public Image portrait;

    [Tooltip("Componente Text per il nome del personaggio")]
    public Text nameText;

    [Tooltip("Componente Text per il livello del personaggio")]
    public Text levelText;

    [Tooltip("GameObject indicatore di selezione (attivato quando il personaggio è selezionato)")]
    public GameObject selectedIndicator;

    // ===================================
    // PUBLIC METHODS - SETUP & CONFIGURATION
    // ===================================

    /// <summary>
    /// Configura il componente con i dati di un personaggio specifico
    /// </summary>
    /// <param name="slot">Slot identificativo del personaggio</param>
    /// <param name="name">Nome visualizzato del personaggio</param>
    /// <param name="portraitSprite">Sprite del portrait (opzionale)</param>
    /// <remarks>
    /// Imposta tutti gli elementi UI con i dati forniti e gestisce fallback appropriati.
    /// Logga dettagli per debugging durante la configurazione.
    /// </remarks>
    public void Setup(CharacterSlot slot, string name, Sprite portraitSprite = null)
    {
        characterSlot = slot;
        characterName = name;

        Debug.Log($"🔧 Setting up CharacterSlotComponent for {name}");
        Debug.Log($"🖼️ Portrait sprite provided: {portraitSprite != null}");
        Debug.Log($"🎨 Portrait UI element: {portrait != null}");

        // Configurazione nome
        if (nameText != null)
            nameText.text = name;
        else
            Debug.LogError("❌ nameText is null!");

        // Configurazione portrait
        if (portrait != null && portraitSprite != null)
        {
            portrait.sprite = portraitSprite;
            portrait.color = Color.white;
            Debug.Log($"✅ Portrait set successfully for {name}");
        }
        else if (portrait != null)
        {
            // Fallback se non c'è immagine - usa colore grigio
            portrait.color = Color.gray;
            Debug.LogWarning($"⚠️ No portrait sprite for {name}, using gray fallback");
        }
        else
        {
            Debug.LogError("❌ Portrait UI element is null!");
        }

        // Configurazione livello (default a Lvl 1)
        if (levelText != null)
            levelText.text = "Lvl 1";
        else
            Debug.LogWarning("⚠️ levelText is null");
    }

    /// <summary>
    /// Imposta lo stato di selezione del componente
    /// </summary>
    /// <param name="selected">True per selezionare, False per deselezionare</param>
    /// <remarks>
    /// Attiva/disattiva l'indicatore visivo di selezione se disponibile
    /// </remarks>
    public void SetSelected(bool selected)
    {
        if (selectedIndicator != null)
            selectedIndicator.SetActive(selected);
    }

    // ===================================
    // PUBLIC METHODS - DATA UPDATE
    // ===================================

    /// <summary>
    /// Aggiorna il livello visualizzato del personaggio
    /// </summary>
    /// <param name="level">Nuovo livello da visualizzare</param>
    /// <remarks>
    /// Aggiorna il componente Text del livello con il formato "Lvl X"
    /// </remarks>
    public void UpdateLevel(int level)
    {
        if (levelText != null)
            levelText.text = $"Lvl {level}";
    }

    /// <summary>
    /// Aggiorna il portrait del personaggio
    /// </summary>
    /// <param name="newPortrait">Nuovo sprite del portrait</param>
    /// <remarks>
    /// Imposta lo sprite e reimposta il colore a bianco per visualizzazione corretta
    /// </remarks>
    public void UpdatePortrait(Sprite newPortrait)
    {
        if (portrait != null)
        {
            portrait.sprite = newPortrait;
            portrait.color = Color.white;
        }
    }

    /// <summary>
    /// Aggiorna il nome visualizzato del personaggio
    /// </summary>
    /// <param name="newName">Nuovo nome da visualizzare</param>
    public void UpdateName(string newName)
    {
        characterName = newName;
        if (nameText != null)
            nameText.text = newName;
    }

    // ===================================
    // PUBLIC METHODS - STATE QUERY
    // ===================================

    /// <summary>
    /// Verifica se il personaggio è attualmente selezionato
    /// </summary>
    /// <returns>True se l'indicatore di selezione è attivo</returns>
    public bool IsSelected()
    {
        return selectedIndicator != null && selectedIndicator.activeSelf;
    }

    /// <summary>
    /// Ottiene il livello corrente visualizzato nel componente
    /// </summary>
    /// <returns>Livello come intero o 1 se non disponibile</returns>
    /// <remarks>
    /// Effettua parsing del testo "Lvl X" per estrarre il valore numerico
    /// </remarks>
    public int GetDisplayedLevel()
    {
        if (levelText != null && !string.IsNullOrEmpty(levelText.text))
        {
            string levelString = levelText.text.Replace("Lvl ", "").Trim();
            if (int.TryParse(levelString, out int level))
                return level;
        }
        return 1; // Valore di default
    }

    // ===================================
    // VALIDATION & DEBUG METHODS
    // ===================================

    /// <summary>
    /// Valida la configurazione del componente
    /// </summary>
    /// <returns>True se tutti gli elementi UI richiesti sono configurati</returns>
    public bool ValidateConfiguration()
    {
        bool isValid = true;

        if (portrait == null)
        {
            Debug.LogError($"❌ CharacterSlotComponent {characterName}: Portrait non assegnato!");
            isValid = false;
        }

        if (nameText == null)
        {
            Debug.LogError($"❌ CharacterSlotComponent {characterName}: NameText non assegnato!");
            isValid = false;
        }

        if (levelText == null)
        {
            Debug.LogWarning($"⚠️ CharacterSlotComponent {characterName}: LevelText non assegnato");
        }

        if (selectedIndicator == null)
        {
            Debug.LogWarning($"⚠️ CharacterSlotComponent {characterName}: SelectedIndicator non assegnato");
        }

        return isValid;
    }

    /// <summary>
    /// Debugga lo stato corrente del componente
    /// </summary>
    /// <returns>Stringa con le informazioni di debug</returns>
    public string GetDebugInfo()
    {
        return $"CharacterSlot: {characterSlot}, " +
               $"Name: {characterName}, " +
               $"Selected: {IsSelected()}, " +
               $"Level: {GetDisplayedLevel()}";
    }

    /// <summary>
    /// Resetta il componente allo stato iniziale
    /// </summary>
    /// <remarks>
    /// Utile per pulizia e riutilizzo del componente
    /// </remarks>
    public void ResetComponent()
    {
        characterSlot = CharacterSlot.None;
        characterName = string.Empty;

        if (portrait != null)
        {
            portrait.sprite = null;
            portrait.color = Color.gray;
        }

        if (nameText != null)
            nameText.text = "Empty";

        if (levelText != null)
            levelText.text = "Lvl -";

        SetSelected(false);
    }
}