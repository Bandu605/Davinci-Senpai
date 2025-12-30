// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/InventoryUIComponent/EquipmentConfirmationDialog.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Handles the equipment confirmation dialog UI for selecting which character to equip items to.
/// Provides visual feedback, character validation, and integration with the EquipmentSystem.
/// Dynamically creates UI elements if not present in the existing UXML structure.
/// </summary>
public class EquipmentConfirmationDialog
{
    private VisualElement root;
    private VisualElement dialogContainer;
    private Label dialogTitle;
    private Label dialogMessage;
    private Button confirmButton;
    private Button cancelButton;

    private System.Action<CharacterSlot> onConfirm;
    private System.Action onCancel;
    private InventoryItem currentItem;

    /// <summary>
    /// Initializes the equipment confirmation dialog with the specified root VisualElement.
    /// </summary>
    /// <param name="root">The root VisualElement of the UI document.</param>
    public EquipmentConfirmationDialog(VisualElement root)
    {
        this.root = root;
        InitializeDialog();
    }

    /// <summary>
    /// Initializes dialog elements, creating them dynamically if they don't exist in the UXML.
    /// </summary>
    private void InitializeDialog()
    {
        dialogContainer = root.Q<VisualElement>("equipment-dialog");
        dialogTitle = root.Q<Label>("dialog-title");
        dialogMessage = root.Q<Label>("dialog-message");
        confirmButton = root.Q<Button>("confirm-equip-button");
        cancelButton = root.Q<Button>("cancel-equip-button");

        if (dialogContainer == null)
        {
            CreateDialogElements();
        }

        confirmButton.clicked += OnConfirm;
        cancelButton.clicked += OnCancel;

        HideDialog();
    }

    /// <summary>
    /// Dynamically creates all dialog UI elements when not found in the existing UXML structure.
    /// </summary>
    private void CreateDialogElements()
    {
        // Create dialog if it doesn't exist in the UI
        dialogContainer = new VisualElement();
        dialogContainer.name = "equipment-dialog";
        dialogContainer.AddToClassList("equipment-dialog");

        var dialogContent = new VisualElement();
        dialogContent.AddToClassList("dialog-content");

        dialogTitle = new Label("Equipment");
        dialogTitle.AddToClassList("dialog-title");

        dialogMessage = new Label();
        dialogMessage.AddToClassList("dialog-message");

        var characterSelection = new VisualElement();
        characterSelection.AddToClassList("character-selection");

        // Add character buttons here
        // For simplicity, showing only unlocked characters

        var buttonContainer = new VisualElement();
        buttonContainer.AddToClassList("dialog-buttons");

        confirmButton = new Button { text = "Equip" };
        confirmButton.AddToClassList("confirm-button");

        cancelButton = new Button { text = "Cancel" };
        cancelButton.AddToClassList("cancel-button");

        buttonContainer.Add(confirmButton);
        buttonContainer.Add(cancelButton);

        dialogContent.Add(dialogTitle);
        dialogContent.Add(dialogMessage);
        dialogContent.Add(characterSelection);
        dialogContent.Add(buttonContainer);

        dialogContainer.Add(dialogContent);
        root.Add(dialogContainer);
    }

    /// <summary>
    /// Shows the equipment confirmation dialog for a specific item.
    /// </summary>
    /// <param name="item">The InventoryItem to be equipped.</param>
    /// <param name="onConfirmCallback">Callback invoked when equipment is confirmed.</param>
    /// <param name="onCancelCallback">Callback invoked when dialog is cancelled.</param>
    public void ShowEquipmentDialog(InventoryItem item, System.Action<CharacterSlot> onConfirmCallback, System.Action onCancelCallback = null)
    {
        currentItem = item;
        onConfirm = onConfirmCallback;
        onCancel = onCancelCallback;

        dialogTitle.text = "Item Equipment";
        dialogMessage.text = $"Who do you want to equip '{item.itemName}' to?";

        // Populate character selection
        PopulateCharacterSelection();

        ShowDialog();
    }

    /// <summary>
    /// Populates the character selection section with buttons for each active party member.
    /// </summary>
    private void PopulateCharacterSelection()
    {
        var characterSelection = dialogContainer.Q<VisualElement>("character-selection");
        if (characterSelection == null) return;

        characterSelection.Clear();

        if (PartyManager.Instance != null)
        {
            foreach (var characterData in PartyManager.Instance.GetActivePartyMembers())
            {
                var characterButton = new Button();
                characterButton.text = characterData.characterName;
                characterButton.AddToClassList("character-option");

                // Disable button if character cannot equip the item
                var equipmentSystem = Object.FindAnyObjectByType<EquipmentSystem>();
                bool canEquip = equipmentSystem?.CanEquipItem(currentItem, characterData.characterSlot) ?? false;
                characterButton.SetEnabled(canEquip);

                if (!canEquip)
                {
                    characterButton.tooltip = "Character cannot equip this item";
                }

                characterButton.clicked += () => OnCharacterSelected(characterData.characterSlot);
                characterSelection.Add(characterButton);
            }
        }
    }

    /// <summary>
    /// Handles character selection from the dialog, updating UI feedback.
    /// </summary>
    /// <param name="characterSlot">The CharacterSlot that was selected.</param>
    private void OnCharacterSelected(CharacterSlot characterSlot)
    {
        // Automatically select the character when clicked
        _selectedCharacterSlot = characterSlot;
        dialogMessage.text = $"Equip '{currentItem.itemName}' to {characterSlot}?";

        // Highlight the selected button
        var characterSelection = dialogContainer.Q<VisualElement>("character-selection");
        foreach (var child in characterSelection.Children())
        {
            if (child is Button button)
            {
                if (button.text == characterSlot.ToString().Replace("_", " "))
                {
                    button.AddToClassList("selected");
                }
                else
                {
                    button.RemoveFromClassList("selected");
                }
            }
        }
    }

    /// <summary>
    /// Handles the confirm button click, invoking the callback with the selected character.
    /// </summary>
    private void OnConfirm()
    {
        if (_selectedCharacterSlot != CharacterSlot.None)
        {
            onConfirm?.Invoke(_selectedCharacterSlot);
            HideDialog();
        }
        else
        {
            Debug.LogWarning("⚠️ No character selected!");
        }
    }

    /// <summary>
    /// Handles the cancel button click, invoking the cancel callback.
    /// </summary>
    private void OnCancel()
    {
        onCancel?.Invoke();
        HideDialog();
    }

    /// <summary>
    /// Displays the dialog and blocks interaction with the underlying UI.
    /// </summary>
    private void ShowDialog()
    {
        dialogContainer.style.display = DisplayStyle.Flex;
        // Block interaction with underlying UI
        root.AddToClassList("dialog-open");
    }

    /// <summary>
    /// Hides the dialog and resets selection state.
    /// </summary>
    private void HideDialog()
    {
        dialogContainer.style.display = DisplayStyle.None;
        root.RemoveFromClassList("dialog-open");
        _selectedCharacterSlot = CharacterSlot.None;
        currentItem = null;
    }

    private CharacterSlot _selectedCharacterSlot = CharacterSlot.None;
}