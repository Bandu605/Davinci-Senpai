// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/UI/InventoryUIComponent/InventoryItemInfoManager.cs
// Version: betha 1.1.1 (FIX: unified CharacterData + XP null-safe)
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine.UIElements;
using UnityEngine;

/// <summary>
/// Manages the display and interaction of item and character information panels in the inventory UI.
/// Handles dynamic creation of UI elements, equipment confirmation dialogs, and statistical display logic.
/// Provides clear separation between item statistics and character statistics for proper UI rendering.
/// </summary>
public class InventoryItemInfoManager
{
    private VisualElement root;
    private VisualElement characterInfoPanel;
    private VisualElement itemInfoPanel;
    private Button equipButton;
    private InventoryItem currentItem;

    // 🔥 TWO separate references for the two statistic sections
    private VisualElement itemStatsSection;      // For items
    private VisualElement characterStatsSection; // For characters

    private EquipmentConfirmationDialog equipmentDialog;

    /// <summary>
    /// Initializes the info manager with the root VisualElement of the inventory UI.
    /// </summary>
    /// <param name="root">The root VisualElement of the UI document.</param>
    public InventoryItemInfoManager(VisualElement root)
    {
        this.root = root;
        InitializePanels();
        InitializeEquipButton();

        equipmentDialog = new EquipmentConfirmationDialog(root);
    }

    /// <summary>
    /// Initializes UI panel references and dynamically creates missing elements.
    /// </summary>
    private void InitializePanels()
    {
        characterInfoPanel = root.Q<VisualElement>("character-info");
        itemInfoPanel = root.Q<VisualElement>("item-info");

        // 🔥 CRITICAL CORRECTION: Find the TWO separate statistic sections
        itemStatsSection = root.Q<VisualElement>("stats-section");
        characterStatsSection = root.Q<VisualElement>("char-stats-section");

        Debug.Log($"📊 Item Stats Section found: {itemStatsSection != null}");
        Debug.Log($"📊 Character Stats Section found: {characterStatsSection != null}");

        if (itemStatsSection == null)
        {
            Debug.LogError("❌ stats-section (items) NOT found!");
        }

        if (characterStatsSection == null)
        {
            Debug.LogError("❌ char-stats-section (characters) NOT found!");
        }

        Debug.Log("🔍 Searching for equip-button...");

        equipButton = root.Q<Button>("equip-button");

        if (equipButton == null)
        {
            equipButton = root.Q<Button>("equip-btn");
            Debug.Log("🔍 Tried 'equip-btn': " + (equipButton != null));
        }

        if (equipButton == null)
        {
            equipButton = root.Q<Button>("btn-equip");
            Debug.Log("🔍 Tried 'btn-equip': " + (equipButton != null));
        }

        if (equipButton == null)
        {
            var actionButtons = root.Q<VisualElement>("action-buttons");
            if (actionButtons != null)
            {
                equipButton = actionButtons.Q<Button>("equip-button");
                Debug.Log("🔍 Searched in action-buttons: " + (equipButton != null));
            }
        }

        if (equipButton == null)
        {
            var allButtons = root.Query<Button>().ToList();
            foreach (var button in allButtons)
            {
                if (button.text.ToLower().Contains("equip") ||
                    button.name.ToLower().Contains("equip"))
                {
                    equipButton = button;
                    Debug.Log($"🔍 Found by text/name: {button.name} - {button.text}");
                    break;
                }
            }
        }

        if (equipButton == null)
        {
            Debug.Log("⚠️ Equip button not found - creating dynamically");
            CreateEquipButton();
        }
        else
        {
            Debug.Log("✅ Equip button found: " + equipButton.name);
        }
    }

    /// <summary>
    /// Dynamically creates an equipment button if not found in the UI.
    /// </summary>
    private void CreateEquipButton()
    {
        var actionButtons = root.Q<VisualElement>("action-buttons");
        if (actionButtons == null)
        {
            Debug.LogError("❌ Cannot create equip button: action-buttons not found");
            return;
        }

        equipButton = new Button { text = "Equip" };
        equipButton.name = "equip-button";
        equipButton.AddToClassList("equip-button");
        equipButton.style.display = DisplayStyle.None;

        actionButtons.Add(equipButton);
        Debug.Log("✅ Equip button created dynamically");
    }

    /// <summary>
    /// Initializes the equipment button with click event handlers.
    /// </summary>
    private void InitializeEquipButton()
    {
        if (equipButton != null)
        {
            equipButton.clicked += OnEquipButtonClicked;
            equipButton.style.display = DisplayStyle.None;
            Debug.Log("✅ Equip button initialized");
        }
        else
        {
            Debug.LogWarning("⚠️ Equip button not found in UI - searched in action-buttons");
        }
    }

    /// <summary>
    /// Displays the character information panel and hides other panels.
    /// </summary>
    public void ShowCharacterInfoPanel()
    {
        if (characterInfoPanel != null)
        {
            characterInfoPanel.style.display = DisplayStyle.Flex;
            Debug.Log("✅ Character info panel shown");
        }
        if (itemInfoPanel != null)
        {
            itemInfoPanel.style.display = DisplayStyle.None;
        }

        if (equipButton != null)
        {
            equipButton.style.display = DisplayStyle.None;
        }

        // 🔥 CRITICAL CORRECTION: DO NOT hide statistics here
        Debug.Log("📊 ShowCharacterInfoPanel completed - statistics handled by other methods");
    }

    /// <summary>
    /// Displays the item information panel and hides other panels.
    /// </summary>
    public void ShowItemInfoPanel()
    {
        if (characterInfoPanel != null)
        {
            characterInfoPanel.style.display = DisplayStyle.None;
        }
        if (itemInfoPanel != null)
        {
            itemInfoPanel.style.display = DisplayStyle.Flex;
            Debug.Log("✅ Item info panel shown");
        }

        if (currentItem == null)
        {
            ShowEmptyItemDetails();
        }

        if (equipButton != null)
        {
            equipButton.style.display = DisplayStyle.None;
        }
    }

    /// <summary>
    /// Updates the item information panel with details of the specified item.
    /// </summary>
    public void UpdateItemInfo(InventoryItem item)
    {
        if (item == null)
        {
            ShowEmptyItemDetails();
            return;
        }

        currentItem = item;

        try
        {
            ShowItemDetailsContent();

            var itemName = root.Q<Label>("item-name");
            var itemDescription = root.Q<Label>("item-description");
            var itemRarity = root.Q<Label>("item-rarity");
            var itemID = root.Q<Label>("item-id");
            var itemIcon = root.Q<VisualElement>("item-icon");

            var hpStat = root.Q<Label>("hp-stat");
            var agilityStat = root.Q<Label>("agility-stat");
            var strengthStat = root.Q<Label>("strength-stat");
            var magicPowerStat = root.Q<Label>("magicpower-stat");
            var accuracyStat = root.Q<Label>("accuracy-stat");

            var itemCategory = root.Q<Label>("item-category");
            var itemType = root.Q<Label>("item-type");
            var itemEquipSlot = root.Q<Label>("item-equip-slot");
            var itemLevel = root.Q<Label>("item-level");

            if (itemName != null)
                itemName.text = $"<color={GetRarityColorHex(item.rarity)}>{item.itemName}</color>";

            if (itemDescription != null)
                itemDescription.text = string.IsNullOrEmpty(item.itemDescription) ? "No description available" : item.itemDescription;

            if (itemID != null)
                itemID.text = $"ID: {item.itemID}";

            if (itemRarity != null)
                itemRarity.text = $"{item.rarity}";

            if (itemIcon != null)
            {
                if (item.itemIcon != null)
                {
                    itemIcon.style.backgroundImage = new StyleBackground(item.itemIcon);
                    itemIcon.style.display = DisplayStyle.Flex;
                }
                else
                {
                    itemIcon.style.backgroundImage = null;
                    itemIcon.style.backgroundColor = new StyleColor(new Color(0.1f, 0.1f, 0.1f, 0.3f));
                }
            }

            if (itemCategory != null) itemCategory.text = ItemIDSystem.GetCategoryName(item.itemID);
            if (itemType != null) itemType.text = ItemIDSystem.GetSubcategoryName(item.itemID);
            if (itemEquipSlot != null) itemEquipSlot.text = item.equipSlot.ToString();
            if (itemLevel != null) itemLevel.text = item.requiredLevel.ToString();

            UpdateStatsVisibility(item, hpStat, agilityStat, strengthStat, magicPowerStat, accuracyStat);
            UpdateEquipButtonVisibility(item);

            Debug.Log($"✅ Info Panel updated for: {item.itemName}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error updating Info Panel: {e.Message}");
        }
    }

    /// <summary>
    /// Displays an empty state for the item information panel.
    /// </summary>
    public void ShowEmptyItemDetails()
    {
        try
        {
            var infoContent = root.Q<VisualElement>("info-content");
            if (infoContent != null)
            {
                infoContent.style.display = DisplayStyle.None;
            }

            var itemName = root.Q<Label>("item-name");
            if (itemName != null)
            {
                itemName.text = "No item selected";
                itemName.style.display = DisplayStyle.Flex;
                itemName.style.unityTextAlign = TextAnchor.MiddleCenter;
                itemName.style.color = new StyleColor(Color.gray);
            }

            if (equipButton != null)
            {
                equipButton.style.display = DisplayStyle.None;
            }

            var itemIcon = root.Q<VisualElement>("item-icon");
            if (itemIcon != null)
            {
                itemIcon.style.display = DisplayStyle.None;
            }

            var itemRarity = root.Q<Label>("item-rarity");
            if (itemRarity != null)
            {
                itemRarity.style.display = DisplayStyle.None;
            }

            var infoSections = root.Query<VisualElement>(className: "info-section").ToList();
            foreach (var section in infoSections)
            {
                section.style.display = DisplayStyle.None;
            }

            currentItem = null;

            Debug.Log("✅ Item Details hidden - no item selected");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error hiding Item Details: {e.Message}");
        }
    }

    /// <summary>
    /// Shows the detailed content of the item information panel.
    /// </summary>
    private void ShowItemDetailsContent()
    {
        try
        {
            var infoContent = root.Q<VisualElement>("info-content");
            if (infoContent != null)
            {
                infoContent.style.display = DisplayStyle.Flex;
            }

            var itemName = root.Q<Label>("item-name");
            if (itemName != null)
            {
                itemName.style.unityTextAlign = TextAnchor.UpperLeft;
                itemName.style.color = new StyleColor(Color.white);
                itemName.style.display = DisplayStyle.Flex;
            }

            var itemIcon = root.Q<VisualElement>("item-icon");
            if (itemIcon != null)
            {
                itemIcon.style.display = DisplayStyle.Flex;
            }

            var itemRarity = root.Q<Label>("item-rarity");
            if (itemRarity != null)
            {
                itemRarity.style.display = DisplayStyle.Flex;
            }

            var infoSections = root.Query<VisualElement>(className: "info-section").ToList();
            foreach (var section in infoSections)
            {
                section.style.display = DisplayStyle.Flex;
            }

            Debug.Log("✅ Item Details shown - item selected");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error showing Item Details: {e.Message}");
        }
    }

    /// <summary>
    /// Updates the visibility and values of item statistics based on the item's properties.
    /// </summary>
    private void UpdateStatsVisibility(InventoryItem item, Label hpStat, Label agilityStat, Label strengthStat,
                                      Label magicPowerStat, Label accuracyStat)
    {
        if (item == null) return;

        bool shouldShowStats = item.ShouldShowStats();
        bool hasStatModifiers = item.HasStatModifiers();

        Debug.Log($"🔍 DEBUG Stats Visibility for {item.itemName}:");
        Debug.Log($"   - ShouldShowStats: {shouldShowStats}");
        Debug.Log($"   - HasStatModifiers: {hasStatModifiers}");
        Debug.Log($"   - HP Modifier: {item.hpModifier}");
        Debug.Log($"   - AGI Modifier: {item.agiModifier}");
        Debug.Log($"   - STR Modifier: {item.strModifier}");
        Debug.Log($"   - MAG Modifier: {item.magModifier}");
        Debug.Log($"   - ACC Modifier: {item.accModifier}");

        // 🔥 USE itemStatsSection instead of generic statsSection
        if (itemStatsSection != null)
        {
            itemStatsSection.style.display = shouldShowStats ? DisplayStyle.Flex : DisplayStyle.None;
            Debug.Log($"📊 ITEM statistics section {(shouldShowStats ? "VISIBLE" : "HIDDEN")} for {item.itemName}");
        }

        if (shouldShowStats && hasStatModifiers)
        {
            if (hpStat != null) hpStat.text = item.hpModifier.ToString("+0;-#");
            if (agilityStat != null) agilityStat.text = item.agiModifier.ToString("+0;-#");
            if (strengthStat != null) strengthStat.text = item.strModifier.ToString("+0;-#");
            if (magicPowerStat != null) magicPowerStat.text = item.magModifier.ToString("+0;-#");
            if (accuracyStat != null) accuracyStat.text = item.accModifier.ToString("+0;-#");

            Debug.Log($"✅ Statistics set for {item.itemName}");
        }
        else
        {
            if (hpStat != null) hpStat.text = "-";
            if (agilityStat != null) agilityStat.text = "-";
            if (strengthStat != null) strengthStat.text = "-";
            if (magicPowerStat != null) magicPowerStat.text = "-";
            if (accuracyStat != null) accuracyStat.text = "-";

            Debug.Log($"❌ Statistics hidden for {item.itemName} (ShouldShow: {shouldShowStats}, HasModifiers: {hasStatModifiers})");
        }
    }

    /// <summary>
    /// Updates the visibility of the equipment button based on item properties.
    /// </summary>
    private void UpdateEquipButtonVisibility(InventoryItem item)
    {
        if (equipButton != null)
        {
            bool isEquippable = item.IsEquippable();
            bool alreadyEquipped = item.isEquipped;

            bool shouldShowButton = isEquippable && !alreadyEquipped;

            equipButton.style.display = shouldShowButton ? DisplayStyle.Flex : DisplayStyle.None;

            if (shouldShowButton)
            {
                equipButton.text = "Equip";
                Debug.Log($"🔧 Equip button visible for: {item.itemName} (Equippable: {item.equipSlot})");
            }
            else if (alreadyEquipped)
            {
                Debug.Log($"🔧 Equip button HIDDEN for: {item.itemName} - Already equipped to {item.characterSlot}");
            }
            else if (!isEquippable)
            {
                Debug.Log($"🔧 Equip button HIDDEN for: {item.itemName} - Not equippable");
            }
        }
    }

    /// <summary>
    /// Updates the equipment button visibility based on current context (active tab).
    /// </summary>
    public void UpdateEquipButtonForCurrentContext(InventoryItem item, InventoryTab currentTab)
    {
        if (equipButton != null && item != null)
        {
            bool isEquippable = item.IsEquippable();
            bool alreadyEquipped = item.isEquipped;

            bool shouldShow = isEquippable && !alreadyEquipped && currentTab != InventoryTab.Party;

            equipButton.style.display = shouldShow ? DisplayStyle.Flex : DisplayStyle.None;

            if (shouldShow)
            {
                equipButton.text = "Equip";
            }
        }
    }

    /// <summary>
    /// Handles equipment button click, showing the confirmation dialog.
    /// </summary>
    private void OnEquipButtonClicked()
    {
        if (currentItem == null) return;

        Debug.Log($"🎯 Equip button clicked for: {currentItem.itemName}");

        equipmentDialog.ShowEquipmentDialog(currentItem, OnEquipmentConfirmed, OnEquipmentCancelled);
    }

    /// <summary>
    /// Callback for confirmed equipment action.
    /// </summary>
    private void OnEquipmentConfirmed(CharacterSlot characterSlot)
    {
        Debug.Log($"✅ Confirmed equipment of {currentItem.itemName} to {characterSlot}");

        var inventoryUI = UnityEngine.Object.FindAnyObjectByType<InventoryUI>();
        if (inventoryUI != null)
        {
            inventoryUI.HandleItemEquipToCharacter(currentItem, characterSlot);
        }
        else
        {
            Debug.LogError("❌ InventoryUI not found in scene!");
        }
    }

    /// <summary>
    /// Callback for cancelled equipment action.
    /// </summary>
    private void OnEquipmentCancelled()
    {
        Debug.Log("❌ Equipment cancelled by user");
    }

    /// <summary>
    /// Updates the character information panel with details of the specified character.
    /// </summary>
    public void UpdateCharacterInfo(CharacterSlot character)
    {
        try
        {
            if (character == CharacterSlot.None)
            {
                ShowEmptyCharacterDetails();
                return;
            }

            Debug.Log($"👤 Updating info for character: {character}");

            // Show correct panel and section
            ShowCharacterInfoPanel();
            ShowCharacterDetailsContent();
            ForceShowStatsForParty();

            // UI elements
            var charName = root.Q<Label>("char-name");
            var charLevel = root.Q<Label>("char-level");
            var charXp = root.Q<Label>("char-xp");      // optional, no problem if missing
            var charPortrait = root.Q<VisualElement>("char-portrait");

            // ------------------------------------------------------------------
            // ✅ FIX 6: USE GLOBAL CharacterData (NOT PartyManager.CharacterData)
            // ------------------------------------------------------------------
            var partyManager = PartyManager.Instance;
            CharacterData characterData =
                partyManager != null ? partyManager.GetCharacterData(character) : null;

            // -------------------------
            // NAME
            // -------------------------
            if (charName != null)
            {
                if (characterData != null && !string.IsNullOrEmpty(characterData.characterName))
                    charName.text = characterData.characterName;
                else
                    charName.text = character.ToString().Replace("_", " ");

                charName.style.unityTextAlign = TextAnchor.UpperLeft;
                charName.style.color = new StyleColor(Color.white);
            }

            // -------------------------
            // PORTRAIT
            // -------------------------
            if (charPortrait != null)
            {
                if (characterData != null && characterData.portrait != null)
                {
                    charPortrait.style.backgroundImage = new StyleBackground(characterData.portrait);
                    charPortrait.style.backgroundColor = new StyleColor(Color.clear);
                }
                else
                {
                    charPortrait.style.backgroundImage = null;
                    charPortrait.style.backgroundColor = new StyleColor(
                        new Color(0.3f, 0.3f, 0.3f, 0.5f)
                    );
                }
            }

            // -------------------------
            // LEVEL
            // -------------------------
            int level = characterData != null ? characterData.level : 1;

            if (charLevel != null)
            {
                charLevel.text = $"Level {level}";
            }

            // -------------------------
            // XP (null-safe)
            // -------------------------
            if (charXp != null)
            {
                // ✅ safe fallback if characterData is null
                int xp = characterData != null ? characterData.currentXp : 0;
                charXp.text = $"XP {xp}";
            }

            // -------------------------
            // STATISTICS
            // -------------------------
            ShowStatsForCharacter(character);
            UpdateCharacterStats(character);

            Debug.Log("✅ UpdateCharacterInfo completed.");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error in UpdateCharacterInfo: {e.Message}");
        }
    }

    /// <summary>
    /// Shows statistics for the specified character.
    /// </summary>
    private void ShowStatsForCharacter(CharacterSlot character)
    {
        try
        {
            if (character == CharacterSlot.None)
            {
                // 🔥 USE characterStatsSection
                if (characterStatsSection != null)
                {
                    characterStatsSection.style.display = DisplayStyle.None;
                    Debug.Log("📊 CHARACTER statistics hidden - no character selected");
                }
                return;
            }

            // 🔥 USE characterStatsSection
            if (characterStatsSection != null)
            {
                characterStatsSection.style.display = DisplayStyle.Flex;
                characterStatsSection.style.visibility = Visibility.Visible;
                characterStatsSection.style.opacity = 1f;
                Debug.Log($"📊 CHARACTER statistics section VISIBLE for {character}");
            }
            else
            {
                Debug.LogError("❌ characterStatsSection is NULL!");
            }

            var statsLabels = new (string name, string className)[]
            {
                ("HP", "char-hp"),
                ("Agility", "char-agility"),
                ("Strength", "char-strength"),
                ("Magic", "char-magic"),
                ("Accuracy", "char-accuracy")
            };

            foreach (var stat in statsLabels)
            {
                var label = root.Q<Label>(stat.className);
                if (label != null)
                {
                    label.style.display = DisplayStyle.Flex;
                    label.style.visibility = Visibility.Visible;
                    label.style.opacity = 1f;
                    Debug.Log($"✅ Statistic {stat.name} VISIBLE");
                }
            }

            Debug.Log($"✅ All statistics made VISIBLE for {character}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error showing statistics for character: {e.Message}");
        }
    }

    /// <summary>
    /// Updates character statistics display with current values.
    /// </summary>
    private void UpdateCharacterStats(CharacterSlot character)
    {
        var partyManager = PartyManager.Instance;
        if (partyManager == null)
        {
            Debug.LogError("❌ PartyManager.Instance is null in UpdateCharacterStats!");
            return;
        }

        var stats = partyManager.GetCharacterTotalStats(character);
        stats.DebugStats($"📊 Statistics for {character}: ");

        var hpLabel = root.Q<Label>("char-hp");
        var agilityLabel = root.Q<Label>("char-agility");
        var strengthLabel = root.Q<Label>("char-strength");
        var magicLabel = root.Q<Label>("char-magic");
        var accuracyLabel = root.Q<Label>("char-accuracy");

        Debug.Log(
            $"🔍 UI elements found for character stats - " +
            $"HP: {hpLabel != null}, AGI: {agilityLabel != null}, STR: {strengthLabel != null}, " +
            $"MAG: {magicLabel != null}, ACC: {accuracyLabel != null}"
        );

        if (hpLabel != null) hpLabel.text = stats.hp.ToString();
        if (agilityLabel != null) agilityLabel.text = stats.agility.ToString();
        if (strengthLabel != null) strengthLabel.text = stats.strength.ToString();
        if (magicLabel != null) magicLabel.text = stats.magic.ToString();
        if (accuracyLabel != null) accuracyLabel.text = stats.accuracy.ToString();

        Debug.Log($"📊 Statistics updated for {character}");
    }

    /// <summary>
    /// Resets all detail panels to empty state.
    /// </summary>
    public void ResetAllDetails()
    {
        ShowEmptyItemDetails();
    }

    /// <summary>
    /// Gets hexadecimal color code for item rarity.
    /// </summary>
    private string GetRarityColorHex(ItemRarity rarity)
    {
        return rarity switch
        {
            ItemRarity.Common => "#FFFFFF",
            ItemRarity.Uncommon => "#00FF00",
            ItemRarity.Rare => "#0070DD",
            ItemRarity.Epic => "#A335EE",
            ItemRarity.Legendary => "#FF8000",
            _ => "#FFFFFF"
        };
    }

    /// <summary>
    /// Displays an empty state for the character information panel.
    /// </summary>
    public void ShowEmptyCharacterDetails()
    {
        try
        {
            var charName = root.Q<Label>("char-name");
            var charLevel = root.Q<Label>("char-level");
            var charXp = root.Q<Label>("char-xp");      // optional
            var charPortrait = root.Q<VisualElement>("char-portrait");

            // Text "Select a Character"
            if (charName != null)
            {
                charName.text = "Select a Character";
                charName.style.unityTextAlign = TextAnchor.MiddleCenter;
                charName.style.color = new StyleColor(Color.gray);
                charName.style.display = DisplayStyle.Flex;
            }

            // Empty portrait
            if (charPortrait != null)
            {
                charPortrait.style.backgroundImage = null;
                charPortrait.style.backgroundColor = new StyleColor(
                    new Color(0.3f, 0.3f, 0.3f, 0.5f)
                );
                charPortrait.style.display = DisplayStyle.Flex;
            }

            // Empty Level / XP
            if (charLevel != null)
                charLevel.text = "Level -";

            if (charXp != null)
                charXp.text = "XP -";

            // Hide stats and reset values
            HideEquipmentSlots();

            if (characterStatsSection != null)
            {
                characterStatsSection.style.display = DisplayStyle.None;
                Debug.Log("📊 CHARACTER statistics section HIDDEN - no character selected");
            }

            var hpLabel = root.Q<Label>("char-hp");
            var agilityLabel = root.Q<Label>("char-agility");
            var strengthLabel = root.Q<Label>("char-strength");
            var magicLabel = root.Q<Label>("char-magic");
            var accuracyLabel = root.Q<Label>("char-accuracy");

            if (hpLabel != null) hpLabel.text = "-";
            if (agilityLabel != null) agilityLabel.text = "-";
            if (strengthLabel != null) strengthLabel.text = "-";
            if (magicLabel != null) magicLabel.text = "-";
            if (accuracyLabel != null) accuracyLabel.text = "-";

            Debug.Log("✅ Empty Character Details - showing 'Select a Character'");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error showing Empty Character Details: {e.Message}");
        }
    }

    /// <summary>
    /// Shows all character details (equipment, portrait, etc.)
    /// </summary>
    private void ShowCharacterDetailsContent()
    {
        try
        {
            // Show portrait
            var charPortrait = root.Q<VisualElement>("char-portrait");
            if (charPortrait != null)
            {
                charPortrait.style.display = DisplayStyle.Flex;
            }

            // Show equipment slots
            ShowEquipmentSlots();

            Debug.Log("✅ Character Details content shown");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error showing Character Details content: {e.Message}");
        }
    }

    /// <summary>
    /// Hides equipment slots
    /// </summary>
    private void HideEquipmentSlots()
    {
        var weaponSlot = root.Q<VisualElement>("weapon-slot");
        var armorSlot = root.Q<VisualElement>("armor-slot");
        var shieldSlot = root.Q<VisualElement>("shield-slot");

        if (weaponSlot != null) weaponSlot.style.display = DisplayStyle.None;
        if (armorSlot != null) armorSlot.style.display = DisplayStyle.None;
        if (shieldSlot != null) shieldSlot.style.display = DisplayStyle.None;

        Debug.Log("🔒 Equipment slots hidden");
    }

    /// <summary>
    /// Shows equipment slots
    /// </summary>
    private void ShowEquipmentSlots()
    {
        var weaponSlot = root.Q<VisualElement>("weapon-slot");
        var armorSlot = root.Q<VisualElement>("armor-slot");
        var shieldSlot = root.Q<VisualElement>("shield-slot");

        if (weaponSlot != null) weaponSlot.style.display = DisplayStyle.Flex;
        if (armorSlot != null) armorSlot.style.display = DisplayStyle.Flex;
        if (shieldSlot != null) shieldSlot.style.display = DisplayStyle.Flex;

        Debug.Log("🔓 Equipment slots shown");
    }

    /// <summary>
    /// Forces statistics display for the Party Manager
    /// </summary>
    public void ForceShowStatsForParty()
    {
        try
        {
            // 🔥 USE characterStatsSection instead of generic statsSection
            if (characterStatsSection != null)
            {
                characterStatsSection.style.display = DisplayStyle.Flex;
                characterStatsSection.style.visibility = Visibility.Visible;
                characterStatsSection.style.opacity = 1f;
                Debug.Log($"📊 CHARACTER statistics section FORCED for Party Manager");
            }
            else
            {
                Debug.LogError("❌ characterStatsSection is NULL in ForceShowStatsForParty!");
            }

            var statsLabels = new (string name, string className)[]
            {
                ("HP", "char-hp"),
                ("Agility", "char-agility"),
                ("Strength", "char-strength"),
                ("Magic", "char-magic"),
                ("Accuracy", "char-accuracy")
            };

            foreach (var stat in statsLabels)
            {
                var label = root.Q<Label>(stat.className);
                if (label != null)
                {
                    label.style.display = DisplayStyle.Flex;
                    label.style.visibility = Visibility.Visible;
                    label.style.opacity = 1f;
                    Debug.Log($"✅ Statistic {stat.name} FORCED VISIBLE");
                }
                else
                {
                    Debug.LogWarning($"⚠️ Label {stat.name} ({stat.className}) not found!");
                }
            }

            Debug.Log($"✅ All CHARACTER statistics FORCED VISIBLE for Party Manager");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Error forcing statistics for Party Manager: {e.Message}");
        }
    }
}
