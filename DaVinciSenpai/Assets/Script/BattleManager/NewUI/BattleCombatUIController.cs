// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/NewUI/BattleCombatUIController.cs
// Version: beta 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;
using BattleSystem;

namespace BattleSystem.UI
{
    /// <summary>
    /// Main controller for the battle UI. Handles turn order display, ability/item selection,
    /// targeting interface, and battle log. Manages visual states and user interactions.
    /// </summary>
    public class BattleCombatUIController : MonoBehaviour
    {
        // ===== SINGLETON PATTERN =====
        /// <summary>Singleton instance for global access to UI controller.</summary>
        public static BattleCombatUIController Instance { get; private set; }
        // ===== UI REFERENCES =====
        [Header("UI Toolkit")]
        [SerializeField] private UIDocument uiDocument; // Reference to the main UI Document
        [SerializeField] private StyleSheet battleStyle; // Custom stylesheet for battle UI

        [Header("UI Settings")]
        [Tooltip("Maximum number of lines in the battle log")]
        [SerializeField] private int maxLogLines = 15;

        [Tooltip("HP label refresh interval (seconds)")]
        [SerializeField] private float hpRefreshInterval = 0.2f;


        // ===== UI ELEMENTS =====
        private VisualElement root; // Root visual element of the UI
        private VisualElement turnContainer; // Container for turn order slots
        private Button btnAttack, btnDefence, btnSpecial, btnItems, btnFight; // Main action buttons
        private Label listTitle, detailsBody; // Text labels for list title and details
        private VisualElement listContainer; // Container for ability/item list
        private Label logText; // Battle log text display
        private Button btnContinue; // Continue button (for modal prompts)
        private VisualElement middleSection; // Central action selection section


        // ===== SYSTEM REFERENCES =====
        private BattleManager bm; // Reference to the BattleManager
        private IFighter currentHero; // Currently selected hero for action selection


        // ===== UI STATE =====
        private bool isTargeting; // Flag indicating if UI is in targeting mode
        private List<IFighter> validTargets = new List<IFighter>(); // List of valid targets for current action
        private List<IFighter> selectedTargets = new List<IFighter>(); // Currently selected targets
        private Category currentCategory = Category.Attack; // Current selected category (Attack/Defence/Special/Items)
        private enum Category { Attack, Defence, Special, Items } // Available action categories


        // ===== UI TRACKING =====
        /// <summary>Set of heroes who have already chosen an action.</summary>
        private readonly HashSet<IFighter> uiChosenHeroes = new HashSet<IFighter>();
        /// <summary>Mapping of fighters to their HP display labels.</summary>
        private readonly Dictionary<IFighter, Label> hpLabels = new Dictionary<IFighter, Label>();
        /// <summary>Mapping of fighters to their portrait visual elements.</summary>
        private readonly Dictionary<IFighter, VisualElement> portraitElements = new Dictionary<IFighter, VisualElement>();


        // ===== BATTLE LOG =====
        private readonly Queue<string> _logLines = new Queue<string>(); // Queue of log messages
        private float _hpRefreshTimer; // Timer for periodic HP label updates


        // ===== EVENTS =====
        /// <summary>Event fired when an ability is selected from the list.</summary>
        public static event Action<IAbility> OnAbilitySelected;
        /// <summary>Event fired when a target is clicked in targeting mode.</summary>
        public static event Action<IFighter> OnTargetClicked;
        /// <summary>Event fired when an item is selected from the inventory.</summary>
        public static event Action<PotionItem> OnItemSelected;
        /// <summary>Event fired when a hero portrait is clicked (for action selection).</summary>
        public event Action<IFighter> OnHeroClicked;


        // ===== INITIALIZATION =====

        /// <summary>
        /// Sets up the Singleton instance. Ensures only one UI controller exists.
        /// </summary>
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        /// <summary>
        /// Initializes UI elements and sets up log message capture when the component is enabled.
        /// </summary>
        private void OnEnable()
        {
            InitializeUI();
            Application.logMessageReceived += OnUnityLog; // Capture Unity console logs for battle log
        }

        /// <summary>
        /// Cleans up log message capture when the component is disabled.
        /// </summary>
        private void OnDisable()
        {
            Application.logMessageReceived -= OnUnityLog;
        }

        /// <summary>
        /// Finds and caches all UI elements, sets up button click handlers, and initializes UI state.
        /// </summary>
        private void InitializeUI()
        {
            if (uiDocument == null) uiDocument = GetComponent<UIDocument>();
            root = uiDocument.rootVisualElement;

            // Add custom stylesheet if provided
            if (battleStyle != null && !root.styleSheets.Contains(battleStyle))
                root.styleSheets.Add(battleStyle);

            // Cache UI element references
            turnContainer = root.Q<VisualElement>("turnorder-container");
            btnAttack = root.Q<Button>("btn-attack");
            btnDefence = root.Q<Button>("btn-defence");
            btnSpecial = root.Q<Button>("btn-special");
            btnItems = root.Q<Button>("btn-items");
            btnFight = root.Q<Button>("btn-fight");
            listTitle = root.Q<Label>("list-title");
            detailsBody = root.Q<Label>("details-body");
            listContainer = root.Q<VisualElement>("list-container");
            logText = root.Q<Label>("log-text");
            btnContinue = root.Q<Button>("btn-continue");
            middleSection = root.Q<VisualElement>("middle");

            // Set up button click events
            if (btnAttack != null) btnAttack.clicked += () => SetCategory(Category.Attack);
            if (btnDefence != null) btnDefence.clicked += () => SetCategory(Category.Defence);
            if (btnSpecial != null) btnSpecial.clicked += () => SetCategory(Category.Special);
            if (btnItems != null) btnItems.clicked += () => SetCategory(Category.Items);
            if (btnFight != null) btnFight.clicked += OnFightClicked;
            if (btnContinue != null) btnContinue.clicked += () => SetContinueVisible(false);

            // Set initial UI state
            SetContinueVisible(false);
            SetFightEnabled(false);

            // Initially show the middle section (for player selection)
            ShowActionSelection();

            // Initial message
            PushLog("Battle UI ready. Select your moves!");
        }

        /// <summary>
        /// Updates HP labels at a fixed interval for smooth visual updates.
        /// </summary>
        private void Update()
        {
            // Periodic HP update
            _hpRefreshTimer += Time.deltaTime;
            if (_hpRefreshTimer >= hpRefreshInterval)
            {
                _hpRefreshTimer = 0f;
                RefreshHpLabelsOnly();
            }
        }


        // ===== VISIBILITY CONTROLS =====

        /// <summary>
        /// Shows the central action selection UI section.
        /// </summary>
        public void ShowActionSelection()
        {
            if (middleSection != null)
            {
                middleSection.RemoveFromClassList("middle--hidden");
                middleSection.AddToClassList("middle--visible");
                middleSection.style.opacity = 1f;
                middleSection.SetEnabled(true);

                Debug.Log($"[UI] Showing action selection");
            }
        }

        /// <summary>
        /// Hides the central action selection UI section.
        /// </summary>
        public void HideActionSelection()
        {
            if (middleSection != null)
            {
                middleSection.RemoveFromClassList("middle--visible");
                middleSection.AddToClassList("middle--hidden");
                middleSection.style.opacity = 0.1f;
                middleSection.SetEnabled(false);

                Debug.Log($"[UI] Hiding action selection");
            }
        }


        // ===== PUBLIC API =====

        /// <summary>
        /// Binds this UI controller to a BattleManager instance.
        /// </summary>
        /// <param name="battleManager">The BattleManager to bind to.</param>
        public void BindBattleManager(BattleManager battleManager)
        {
            bm = battleManager;
            uiChosenHeroes.Clear();
            RefreshTurnOrder();
            RefreshFightButtonState();
        }

        /// <summary>
        /// Displays a message about turn order in the battle log.
        /// </summary>
        public void ShowTurnOrderMessage()
        {
            PushLog("Turn order displayed from left to right.");
        }

        /// <summary>
        /// Enters hero selection mode (choosing which hero to act with).
        /// Shows action selection UI and resets targeting state.
        /// </summary>
        public void EnterHeroSelectionMode()
        {
            isTargeting = false;
            validTargets.Clear();
            selectedTargets.Clear();

            // Always show move selection when entering hero selection mode
            ShowActionSelection();

            if (detailsBody != null) detailsBody.text = "Select a move...";
            RefreshTurnOrder();
            RebuildList();
        }

        /// <summary>
        /// Enters targeting mode for selecting ability/item targets.
        /// </summary>
        public void BeginTargetingMode()
        {
            isTargeting = true;
            if (detailsBody != null) detailsBody.text = "Choose targets...";
            RefreshTurnOrder();
        }

        /// <summary>
        /// Exits targeting mode and returns to hero/action selection.
        /// </summary>
        public void ExitTargetingMode()
        {
            isTargeting = false;
            validTargets.Clear();
            selectedTargets.Clear();

            // When exiting targeting mode, return to move selection
            ShowActionSelection();

            RefreshTurnOrder();
        }

        /// <summary>
        /// Updates visual highlighting for valid and selected targets.
        /// </summary>
        /// <param name="valid">List of valid targets for the current action.</param>
        /// <param name="selected">List of currently selected targets.</param>
        public void UpdateTargetingVisuals(List<IFighter> valid, List<IFighter> selected)
        {
            validTargets = valid ?? new List<IFighter>();
            selectedTargets = selected ?? new List<IFighter>();
            ApplyTargetingVisuals();
        }

        /// <summary>
        /// Sets a hint text in the details area and optionally logs it.
        /// </summary>
        /// <param name="text">The hint text to display.</param>
        public void SetTargetingHint(string text)
        {
            if (detailsBody != null) detailsBody.text = text ?? "";
            if (!string.IsNullOrEmpty(text)) PushLog(text);
        }

        /// <summary>
        /// Begins hero selection by focusing on the first alive hero.
        /// </summary>
        public void BeginHeroSelection()
        {
            if (bm == null || bm.heroes == null) return;
            var first = bm.heroes.FirstOrDefault(h => h != null && !h.IsDead());
            if (first != null) SetCurrentHero(first);
        }

        /// <summary>
        /// Sets the currently active hero for action selection.
        /// </summary>
        /// <param name="hero">The hero to set as current.</param>
        public void SetCurrentHero(IFighter hero)
        {
            if (isTargeting) return;

            currentHero = hero;
            SetCategory(Category.Attack);
            RefreshTurnOrder();
            RebuildList();

            if (currentHero != null)
                PushLog($"Select a move for {currentHero.fighterName}.");
        }

        /// <summary>
        /// Notifies the UI that a hero has chosen an action.
        /// Updates UI state and battle log.
        /// </summary>
        /// <param name="hero">The hero who chose an action.</param>
        /// <param name="ability">The ability that was chosen.</param>
        public void NotifyActionChosen(IFighter hero, IAbility ability)
        {
            if (hero != null) uiChosenHeroes.Add(hero);
            RefreshTurnOrder();
            RefreshFightButtonState();

            if (hero != null && ability != null)
                PushLog($"{hero.fighterName} chooses {ability.Name}.");
        }

        /// <summary>
        /// Forces the UI to rebuild the current list (Abilities or Items).
        /// Useful after consuming an item to refresh the visible list immediately.
        /// </summary>
        public void ForceRefreshCurrentList()
        {
            RebuildList();
        }


        // ===== TURN ORDER UI =====

        /// <summary>
        /// Rebuilds the turn order display with current fighter information.
        /// </summary>
        public void RefreshTurnOrder()
        {
            if (turnContainer == null || bm == null) return;

            turnContainer.Clear();
            hpLabels.Clear();
            portraitElements.Clear();

            var order = GetTurnOrderSafe();
            if (order == null || order.Count == 0) return;

            foreach (var fighter in order)
            {
                if (fighter == null) continue;

                var slot = new VisualElement();
                slot.AddToClassList("turn-slot");
                slot.AddToClassList(GetTurnSlotClass(fighter));

                // PORTRAIT with image if available
                var portrait = new VisualElement();
                portrait.AddToClassList("turn-slot__portrait");

                // Load portrait if available
                if (fighter.OriginatingData != null && fighter.OriginatingData.portrait != null)
                {
                    portrait.style.backgroundImage = new StyleBackground(fighter.OriginatingData.portrait);
                }
                else
                {
                    // Fallback color based on fighter type
                    var fallbackColor = fighter is Hero ?
                        new Color(0.2f, 0.4f, 0.8f, 0.6f) :
                        new Color(0.8f, 0.2f, 0.2f, 0.6f);
                    portrait.style.backgroundColor = fallbackColor;
                }

                portraitElements[fighter] = portrait;

                // Name
                var nameLabel = new Label(fighter.fighterName ?? "Unknown");
                nameLabel.AddToClassList("turn-slot__name");

                // HP
                var hpLabel = new Label(GetHPText(fighter));
                hpLabel.AddToClassList("turn-slot__hp");
                hpLabels[fighter] = hpLabel;

                // Assemble slot
                slot.Add(portrait);
                slot.Add(nameLabel);
                slot.Add(hpLabel);

                // Click handler
                slot.RegisterCallback<ClickEvent>(_ =>
                {
                    if (fighter == null) return;

                    if (isTargeting)
                    {
                        if (validTargets.Contains(fighter))
                            OnTargetClicked?.Invoke(fighter);
                        return;
                    }

                    if (fighter is Hero)
                        OnHeroClicked?.Invoke(fighter);
                });

                turnContainer.Add(slot);
            }

            if (isTargeting) ApplyTargetingVisuals();
        }

        /// <summary>
        /// Updates only HP labels without rebuilding the entire turn order.
        /// Called periodically for performance.
        /// </summary>
        private void RefreshHpLabelsOnly()
        {
            if (hpLabels.Count == 0) return;
            foreach (var kv in hpLabels)
            {
                if (kv.Key == null || kv.Value == null) continue;
                kv.Value.text = GetHPText(kv.Key);

                // Update HP color based on percentage
                UpdateHpLabelColor(kv.Key, kv.Value);
            }
        }

        /// <summary>
        /// Updates the color of an HP label based on HP percentage.
        /// </summary>
        /// <param name="fighter">The fighter whose HP is being displayed.</param>
        /// <param name="hpLabel">The label to update.</param>
        private void UpdateHpLabelColor(IFighter fighter, Label hpLabel)
        {
            if (fighter.OriginatingData == null) return;

            var maxHp = fighter.OriginatingData.TotalStats.hp;
            var currentHp = fighter.currentHp;
            var hpPercent = maxHp > 0 ? currentHp / maxHp : 0;

            if (hpPercent <= 0.25f)
                hpLabel.style.color = new StyleColor(new Color(1f, 0.4f, 0.4f, 1f)); // Red for low HP
            else if (hpPercent <= 0.5f)
                hpLabel.style.color = new StyleColor(new Color(1f, 0.8f, 0.4f, 1f)); // Orange
            else
                hpLabel.style.color = new StyleColor(new Color(0.6f, 1f, 0.6f, 1f)); // Green
        }

        /// <summary>
        /// Applies visual highlighting to valid and selected targets in the turn order.
        /// </summary>
        private void ApplyTargetingVisuals()
        {
            if (turnContainer == null) return;

            // Remove previous targeting classes
            foreach (var child in turnContainer.Children())
            {
                child.RemoveFromClassList("turn-slot--targetable");
                child.RemoveFromClassList("turn-slot--targetselected");
            }

            var order = GetTurnOrderSafe();
            for (int i = 0; i < order.Count && i < turnContainer.childCount; i++)
            {
                var f = order[i];
                var ve = turnContainer.ElementAt(i);

                if (validTargets.Contains(f))
                    ve.AddToClassList("turn-slot--targetable");

                if (selectedTargets.Contains(f))
                    ve.AddToClassList("turn-slot--targetselected");
            }
        }

        /// <summary>
        /// Determines the CSS class for a turn slot based on fighter state.
        /// </summary>
        /// <param name="fighter">The fighter to evaluate.</param>
        /// <returns>The appropriate CSS class name.</returns>
        private string GetTurnSlotClass(IFighter fighter)
        {
            if (fighter == null) return "turn-slot--enemy";

            if (!(fighter is Hero))
                return "turn-slot--enemy";

            if (currentHero == fighter)
                return "turn-slot--hero-active";

            if (uiChosenHeroes.Contains(fighter))
                return "turn-slot--hero-chosen";

            if (HasChosenActionReflection(fighter))
                return "turn-slot--hero-chosen";

            return "turn-slot--hero-pending";
        }


        // ===== LIST MANAGEMENT =====

        /// <summary>
        /// Changes the current category (Attack/Defence/Special/Items) and rebuilds the list.
        /// </summary>
        /// <param name="cat">The category to switch to.</param>
        private void SetCategory(Category cat)
        {
            if (isTargeting) return;
            currentCategory = cat;
            RebuildList();
        }

        /// <summary>
        /// Rebuilds the list of abilities or items based on the current category.
        /// </summary>
        private void RebuildList()
        {
            if (listContainer == null) return;

            listContainer.Clear();
            if (detailsBody != null) detailsBody.text = "Select a move...";

            if (currentHero == null)
            {
                if (listTitle != null) listTitle.text = "SELECT A CHARACTER";
                return;
            }

            // ✅ IMPORTANT: If Items category, show items list (not abilities)
            if (currentCategory == Category.Items)
            {
                if (listTitle != null) listTitle.text = "FOOD & POTIONS";
                BuildItemList();
                return;
            }

            // Filter abilities by category
            AbilityType desiredType = AbilityType.Attack;
            if (currentCategory == Category.Defence) desiredType = AbilityType.Defence;
            if (currentCategory == Category.Special) desiredType = AbilityType.Special;

            if (listTitle != null) listTitle.text = currentCategory.ToString().ToUpperInvariant();

            var abilities = currentHero.abilities?
                .Where(a => a != null && a.Type == desiredType)
                .OrderBy(a => a.Name)
                .ToList() ?? new List<IAbility>();

            if (abilities.Count == 0)
            {
                listContainer.Add(BuildRow("No moves", "No moves in this category.", null));
                return;
            }

            foreach (var ab in abilities)
            {
                listContainer.Add(BuildRow(
                    ab.Name,
                    ab.Description,
                    () => OnAbilitySelected?.Invoke(ab)
                ));
            }
        }

        /// <summary>
        /// Builds the item list from the BattleItemManager's inventory.
        /// Filters out items with quantity zero.
        /// </summary>
        private void BuildItemList()
        {
            // 🔴 First, ensure BattleItemManager has the correct state
            if (BattleItemManager.Instance != null)
            {
                // Remove potions with quantity 0 before displaying
                BattleItemManager.Instance.availablePotions.RemoveAll(p =>
                {
                    if (p == null) return true;
                    int qty = BattleItemManager.Instance.GetQuantity(p);
                    return qty <= 0;
                });
            }

            if (BattleItemManager.Instance == null || BattleItemManager.Instance.availablePotions == null)
            {
                listContainer.Add(BuildRow("No items", "No items available.", null));
                return;
            }

            var items = BattleItemManager.Instance.availablePotions;
            if (items.Count == 0)
            {
                listContainer.Add(BuildRow("No items", "Inventory is empty.", null));
                return;
            }

            foreach (var item in items)
            {
                if (item == null) continue;

                int qty = 0;
                if (BattleItemManager.Instance != null)
                    qty = BattleItemManager.Instance.GetQuantity(item);

                // 🔴 DO NOT show items with quantity 0
                if (qty <= 0) continue;

                string title = $"{item.itemName}  x{qty}";

                var row = BuildRow(
                    title,
                    GetItemDescription(item),
                    qty > 0 ? () => OnItemSelected?.Invoke(item) : (Action)null
                );

                // Add icon if available
                if (item.itemIcon != null)
                {
                    var icon = new VisualElement();
                    icon.style.width = 40;
                    icon.style.height = 40;
                    icon.style.backgroundImage = new StyleBackground(item.itemIcon);
                    icon.style.alignSelf = Align.Center;
                    row.Add(icon);
                }

                listContainer.Add(row);
            }
        }

        /// <summary>
        /// Generates a descriptive string for an item's effects.
        /// </summary>
        /// <param name="item">The potion item to describe.</param>
        /// <returns>A formatted string listing all stat modifiers.</returns>
        private string GetItemDescription(PotionItem item)
        {
            var effects = new List<string>();

            if (item.hpModifier != 0)
                effects.Add($"HP: {(item.hpModifier > 0 ? "+" : "")}{item.hpModifier:F0}");
            if (item.agiModifier != 0)
                effects.Add($"AGI: {(item.agiModifier > 0 ? "+" : "")}{item.agiModifier:F0}");
            if (item.strModifier != 0)
                effects.Add($"STR: {(item.strModifier > 0 ? "+" : "")}{item.strModifier:F0}");
            if (item.magModifier != 0)
                effects.Add($"MAG: {(item.magModifier > 0 ? "+" : "")}{item.magModifier:F0}");
            if (item.accModifier != 0)
                effects.Add($"ACC: {(item.accModifier > 0 ? "+" : "")}{item.accModifier:F0}");

            return effects.Count > 0 ? string.Join(" | ", effects) : "No effects";
        }

        /// <summary>
        /// Builds a single row for the ability/item list.
        /// </summary>
        /// <param name="title">The main title/text of the row.</param>
        /// <param name="sub">The subtitle/description of the row.</param>
        /// <param name="onClick">Action to execute when the row is clicked (null for disabled rows).</param>
        /// <returns>A VisualElement representing the list row.</returns>
        private VisualElement BuildRow(string title, string sub, Action onClick)
        {
            var row = new VisualElement();
            row.AddToClassList("list-row");

            var left = new VisualElement
            {
                style =
            {
                flexDirection = FlexDirection.Column,
                flexGrow = 1,
                justifyContent = Justify.Center
            }
            };

            var name = new Label(title ?? "");
            name.AddToClassList("list-row__name");

            var desc = new Label(sub ?? "");
            desc.AddToClassList("list-row__sub");

            left.Add(name);
            left.Add(desc);
            row.Add(left);

            if (onClick != null)
            {
                row.RegisterCallback<ClickEvent>(_ => onClick());
            }
            else
            {
                row.style.opacity = 0.6f;
            }

            return row;
        }


        // ===== FIGHT BUTTON =====

        /// <summary>
        /// Refreshes the state of the Fight button based on whether all heroes have chosen actions.
        /// </summary>
        private void RefreshFightButtonState()
        {
            if (bm == null) { SetFightEnabled(false); return; }

            var livingHeroes = bm.heroes?.Where(h => h != null && !h.IsDead()).ToList() ?? new List<IFighter>();
            bool allChosen = livingHeroes.Count > 0 && livingHeroes.All(h => uiChosenHeroes.Contains(h) || HasChosenActionReflection(h));
            SetFightEnabled(allChosen);
        }

        /// <summary>
        /// Enables or disables the Fight button.
        /// </summary>
        /// <param name="enabled">True to enable the button, false to disable.</param>
        private void SetFightEnabled(bool enabled)
        {
            if (btnFight != null)
            {
                btnFight.SetEnabled(enabled);
                btnFight.text = enabled ? "FIGHT!" : "Waiting...";
            }
        }

        /// <summary>
        /// Handles click on the Fight button. Triggers battle resolution.
        /// </summary>
        private void OnFightClicked()
        {
            if (bm == null) return;
            if (isTargeting)
            {
                PushLog("Select targets first.");
                return;
            }

            PushLog("All heroes ready! Starting resolution...");

            // Hide move selection when proceeding to resolution
            HideActionSelection();

            bm.SetState(new ResolutionPhaseState());
        }


        // ===== BATTLE LOG =====

        /// <summary>
        /// Callback for Unity log messages. Filters and translates battle-relevant logs.
        /// </summary>
        private void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (string.IsNullOrEmpty(condition)) return;

            // Clean the message
            string cleanedMessage = CleanLogMessage(condition);

            // Check if it's a relevant battle log
            if (!IsBattleRelevantLog(cleanedMessage)) return;

            // Translate the message
            string translated = TranslateBattleLog(cleanedMessage);

            if (!string.IsNullOrEmpty(translated))
            {
                // Remove timestamps and other technical information
                translated = RemoveTimestamp(translated);
                translated = CleanTechnicalDetails(translated);
                PushLog(translated);
            }
        }

        /// <summary>
        /// Removes rich text tags from log messages.
        /// </summary>
        /// <param name="message">The raw log message.</param>
        /// <returns>The cleaned message without rich text tags.</returns>
        private string CleanLogMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return message;

            // Remove all rich text tags
            message = Regex.Replace(message, @"<color=.*?>", "");
            message = Regex.Replace(message, @"</color>", "");
            message = Regex.Replace(message, @"<b>", "");
            message = Regex.Replace(message, @"</b>", "");
            message = Regex.Replace(message, @"<i>", "");
            message = Regex.Replace(message, @"</i>", "");

            return message.Trim();
        }

        /// <summary>
        /// Removes Unity timestamps from log messages.
        /// </summary>
        /// <param name="message">The log message.</param>
        /// <returns>The message without timestamps.</returns>
        private string RemoveTimestamp(string message)
        {
            if (string.IsNullOrEmpty(message)) return message;

            // Remove timestamps like [2048:23]
            message = Regex.Replace(message, @"\[\d+:\d+\]\s*", "");
            message = Regex.Replace(message, @"\[VFX Trace\]\s*", "");
            message = Regex.Replace(message, @"\[.*?\]\s*", "");

            return message.Trim();
        }

        /// <summary>
        /// Removes technical details like coordinates and internal method names.
        /// </summary>
        /// <param name="message">The log message.</param>
        /// <returns>The cleaned message.</returns>
        private string CleanTechnicalDetails(string message)
        {
            if (string.IsNullOrEmpty(message)) return message;

            message = Regex.Replace(message, @"\([-\d\.]+,\s*[-\d\.]+,\s*[-\d\.]+\)", "");
            message = Regex.Replace(message, @"\bSD_.*?\b", "");
            message = Regex.Replace(message, @"\bfrom int.*?\b", "");
            message = Regex.Replace(message, @"\bto int.*?\b", "");
            message = Regex.Replace(message, @"\s+", " ");

            return message.Trim();
        }

        /// <summary>
        /// Determines if a log message is relevant to the battle UI.
        /// </summary>
        /// <param name="message">The log message to check.</param>
        /// <returns>True if the message should be displayed in the battle log.</returns>
        private bool IsBattleRelevantLog(string message)
        {
            string lower = message.ToLower();

            if (lower.Contains("vfx trace")) return false;
            if (lower.Contains("playing")) return false;
            if (lower.Contains("from") && lower.Contains("to") && lower.Contains("at (")) return false;
            if (lower.Contains("int ") || lower.Contains("intt ")) return false;
            if (lower.Contains("gargoyle's hp by too")) return false;

            if (lower.Contains("turn order displayed from left to right")) return false;
            if (lower.Contains("procedure halt")) return false;
            if (lower.Contains("process effect:")) return false;
            if (lower.Contains("auto-applying selected targets to subsequent effect:")) return false;
            if (lower.Contains("shito selected acid ink")) return false;
            if (lower.Contains("process effect:")) return false;

            if (lower.Contains("--- round") && lower.Contains("start ---")) return true;
            if (lower.Contains("--- end of round stats ---")) return true;
            if (lower.Contains("--- battle over! ---")) return true;
            if (lower.Contains("battle over")) return true;
            if (lower.Contains("turn order:")) return true;
            if (lower.Contains("action chosen")) return true;
            if (lower.Contains("chooses") && !lower.Contains("selected")) return true;
            if (lower.Contains("attacked") || lower.Contains("hits")) return true;
            if (lower.Contains("missed")) return true;
            if (lower.Contains("damage")) return true;
            if (lower.Contains("heal") || lower.Contains("heals")) return true;
            if (lower.Contains("buff") || lower.Contains("debuff")) return true;
            if (lower.Contains("counter") || lower.Contains("interrupt")) return true;
            if (lower.Contains("summon")) return true;
            if (lower.Contains("stance")) return true;
            if (lower.Contains("protection")) return true;
            if (lower.Contains("preparation")) return true;
            if (lower.Contains("reflection")) return true;
            if (lower.Contains("human wall")) return true;
            if (lower.Contains("servant sacrifice")) return true;
            if (lower.Contains("absolute form")) return true;
            if (lower.Contains("fatal hit") || lower.Contains("powerful hit") || lower.Contains("destructive hit")) return true;
            if (lower.Contains("normal hit")) return true;
            if (lower.Contains("shield absorbed")) return true;
            if (lower.Contains("hp:") && lower.Contains("->")) return true;
            if (lower.Contains("perfect balance")) return true;
            if (lower.Contains("resolution phase")) return true;
            if (lower.Contains("enemy selection phase")) return true;

            return false;
        }

        /// <summary>
        /// Translates raw Unity log messages into user-friendly battle log entries.
        /// </summary>
        /// <param name="raw">The raw log message.</param>
        /// <returns>A formatted battle log entry.</returns>
        private string TranslateBattleLog(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return raw;

            string originalRaw = raw;
            string s = raw.ToLower();

            if (s.Contains("--- round") && s.Contains("start ---"))
            {
                var match = Regex.Match(raw, @"--- ROUND (\d+) START ---", RegexOptions.IgnoreCase);
                if (match.Success)
                    return $"=== ROUND {match.Groups[1].Value} ===";
                return "=== ROUND START ===";
            }

            if (s.Contains("--- end of round stats ---"))
                return "=== END OF ROUND ===";

            if (s.Contains("--- battle over! ---"))
                return "=== BATTLE OVER ===";

            if (s.Contains("turn order:"))
            {
                string order = originalRaw.Replace("Turn Order: ", "");
                order = order.Replace("<b>Turn Order:</b> ", "");
                return $"Turn order: {order}";
            }

            if (s.Contains("[action chosen]"))
            {
                var match = Regex.Match(raw, @"\[ACTION CHOSEN\] (.+?) selects '(.+?)'", RegexOptions.IgnoreCase);
                if (match.Success)
                    return $"{match.Groups[1].Value} chooses {match.Groups[2].Value}";
            }

            // fallback
            return originalRaw;
        }

        /// <summary>
        /// Adds a line to the battle log display.
        /// </summary>
        /// <param name="line">The line to add to the log.</param>
        private void PushLog(string line)
        {
            if (logText == null) return;

            // Avoid duplicate consecutive lines
            if (_logLines.Count > 0 && _logLines.Last() == line)
                return;

            _logLines.Enqueue(line);

            // Maintain maximum log length
            while (_logLines.Count > maxLogLines)
                _logLines.Dequeue();

            logText.text = string.Join("\n", _logLines);

            // Auto-scroll to bottom
            var parentScroll = logText.parent as ScrollView;
            if (parentScroll != null)
            {
                parentScroll.scrollOffset = new Vector2(0, float.MaxValue);
            }
        }

        /// <summary>
        /// Shows or hides the Continue button.
        /// </summary>
        /// <param name="visible">True to show the button, false to hide it.</param>
        private void SetContinueVisible(bool visible)
        {
            if (btnContinue == null) return;
            btnContinue.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }


        // ===== HELPER METHODS =====

        /// <summary>
        /// Formats HP as "current/max" for display.
        /// </summary>
        /// <param name="f">The fighter whose HP to format.</param>
        /// <returns>Formatted HP string.</returns>
        private string GetHPText(IFighter f)
        {
            if (f == null) return "0/0";

            int cur = Mathf.RoundToInt(f.currentHp);
            int max = 0;

            if (f.OriginatingData != null)
                max = Mathf.RoundToInt(f.OriginatingData.TotalStats.hp);
            else
                max = Mathf.RoundToInt(f.currentHp);

            if (max <= 0) return "0/0";
            return $"{cur}/{max}";
        }

        /// <summary>
        /// Safely retrieves the current turn order from BattleManager using reflection.
        /// </summary>
        /// <returns>List of fighters in turn order.</returns>
        private List<IFighter> GetTurnOrderSafe()
        {
            object v = GetField(bm, "_turnOrder", "turnOrder", "TurnOrder", "_initiativeOrder", "initiativeOrder");
            if (v is List<IFighter> list) return list;
            if (v is IEnumerable<IFighter> en) return en.ToList();
            return new List<IFighter>();
        }

        /// <summary>
        /// Checks if a fighter has chosen an action using reflection on BattleManager.
        /// </summary>
        /// <param name="fighter">The fighter to check.</param>
        /// <returns>True if the fighter has chosen an action.</returns>
        private bool HasChosenActionReflection(IFighter fighter)
        {
            object dictObj = GetField(bm, "_chosenActions", "chosenActions", "ChosenActions");
            if (dictObj == null || fighter == null) return false;

            var containsKey = dictObj.GetType().GetMethod("ContainsKey");
            if (containsKey == null) return false;

            try { return (bool)containsKey.Invoke(dictObj, new object[] { fighter }); }
            catch { return false; }
        }

        /// <summary>
        /// Helper method to get a field or property value via reflection.
        /// </summary>
        /// <param name="obj">The object to inspect.</param>
        /// <param name="names">Possible names of the field/property.</param>
        /// <returns>The field/property value, or null if not found.</returns>
        private static object GetField(object obj, params string[] names)
        {
            if (obj == null) return null;
            var t = obj.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (var n in names)
            {
                var f = t.GetField(n, flags);
                if (f != null) return f.GetValue(obj);

                var p = t.GetProperty(n, flags);
                if (p != null) return p.GetValue(obj);
            }
            return null;
        }


        // ===== DEBUG/UTILITY =====

        /// <summary>
        /// Forces a full UI refresh (turn order and list).
        /// Context menu accessible in Unity Editor.
        /// </summary>
        [ContextMenu("Force UI Refresh")]
        public void ForceUIRefresh()
        {
            if (bm != null)
            {
                RefreshTurnOrder();
                RebuildList();
                PushLog("UI manually refreshed.");
            }
        }

        /// <summary>
        /// Tests portrait loading for all heroes.
        /// Context menu accessible in Unity Editor.
        /// </summary>
        [ContextMenu("Test Portrait Loading")]
        public void TestPortraitLoading()
        {
            if (bm == null || bm.heroes == null) return;

            foreach (var hero in bm.heroes)
            {
                if (hero?.OriginatingData?.portrait != null)
                {
                    Debug.Log($"Portrait found for {hero.fighterName}: {hero.OriginatingData.portrait.name}");
                }
                else
                {
                    Debug.LogWarning($"No portrait for {hero?.fighterName ?? "NULL"}");
                }
            }
        }
    }
}