// -----------------------------------------------------------------------------------------
// File: Scripts/Cheat/DeveloperConsole.cs
// Version: betha 1.1.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;
using System.Collections.Generic;
using System.Reflection;

/// <summary>
/// Singleton MonoBehaviour providing in-game developer console functionality.
/// Enables runtime cheat execution and debugging commands through a GUI-based interface.
/// Supports various game manipulation commands for testing and development purposes.
/// </summary>
/// <remarks>
/// The console is activated/deactivated with the TAB key and can optionally pause the game.
/// Commands are parsed and executed through reflection and direct system manipulation.
/// </remarks>
public class DeveloperConsole : MonoBehaviour
{
    /// <summary>
    /// Static singleton instance of the DeveloperConsole.
    /// Ensures only one console exists across scene transitions.
    /// </summary>
    public static DeveloperConsole Instance { get; private set; }

    [Header("Configuration")]
    [Tooltip("Global toggle for enabling/disabling the developer console system")]
    [SerializeField] private bool enableConsole = true;

    [Tooltip("Whether game time should pause when console is open")]
    [SerializeField] private bool pauseGameWhenOpen = false;

    [Header("Mona Lisa Fragment Prefabs")]
    [Tooltip("Prefab reference for Mona Lisa fragment 1 - used for inventory cheat")]
    [SerializeField] private GameObject monaFragmentPrefab1;

    [Tooltip("Prefab reference for Mona Lisa fragment 2 - used for inventory cheat")]
    [SerializeField] private GameObject monaFragmentPrefab2;

    [Tooltip("Prefab reference for Mona Lisa fragment 3 - used for inventory cheat")]
    [SerializeField] private GameObject monaFragmentPrefab3;

    [Tooltip("Prefab reference for Mona Lisa fragment 4 - used for inventory cheat")]
    [SerializeField] private GameObject monaFragmentPrefab4;

    [Tooltip("Prefab reference for Mona Lisa fragment 5 - used for inventory cheat")]
    [SerializeField] private GameObject monaFragmentPrefab5;

    [Tooltip("Prefab reference for Mona Lisa fragment 6 - used for inventory cheat")]
    [SerializeField] private GameObject monaFragmentPrefab6;

    /// <summary>
    /// Current visibility state of the console GUI.
    /// </summary>
    private bool showConsole = false;

    /// <summary>
    /// Current text input in the command field.
    /// </summary>
    private string commandInput = string.Empty;

    /// <summary>
    /// Flag indicating console was just opened, used for UI focus management.
    /// </summary>
    private bool justOpened = false;

    /// <summary>
    /// Initializes the singleton instance and ensures persistence across scenes.
    /// Destroys duplicate instances to maintain singleton pattern.
    /// </summary>
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[DEV CONSOLE] Instance creata");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Processes input for console toggle and manages game pause state.
    /// Listens for TAB key to open console when closed.
    /// </summary>
    private void Update()
    {
        if (!enableConsole) return;

        // Open only when closed — using TAB key
        if (!showConsole && Input.GetKeyDown(KeyCode.Tab))
        {
            showConsole = true;
            justOpened = true;
            if (pauseGameWhenOpen)
                Time.timeScale = 0f;
        }
    }

    /// <summary>
    /// Handles GUI rendering for the developer console interface.
    /// Manages input events, command submission, and console display.
    /// </summary>
    /// <remarks>
    /// Uses Unity's legacy IMGUI system for rapid prototyping and debugging.
    /// Console closes with TAB key (not ESC) to avoid UI navigation conflicts.
    /// </remarks>
    private void OnGUI()
    {
        if (!showConsole) return;

        Event e = Event.current;

        // 🔥 CLOSE WITH TAB (and NOT ESC)
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Tab)
        {
            showConsole = false;
            justOpened = false;

            if (pauseGameWhenOpen)
                Time.timeScale = 1f;

            e.Use();
            return;
        }

        // 🔥 ENTER intercepted BEFORE the TextField
        if (e.type == EventType.KeyDown &&
            (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
        {
            HandleCommand(commandInput);
            commandInput = string.Empty;

            e.Use(); // prevents the TextField from "eating" the event
        }

        // ─────────────────────────────────────────────
        // UI DRAWING
        // ─────────────────────────────────────────────
        float width = Screen.width * 0.6f;
        float height = 80f;
        float x = (Screen.width - width) / 2f;
        float y = 10f;

        GUI.Box(new Rect(x, y, width, height), "Developer Console (TAB = chiudi)");

        GUILayout.BeginArea(new Rect(x + 10f, y + 30f, width - 20f, height - 40f));
        GUILayout.Label("Comando:");

        GUI.SetNextControlName("ConsoleTextField");
        commandInput = GUILayout.TextField(commandInput);

        if (justOpened)
        {
            GUI.FocusControl("ConsoleTextField");
            justOpened = false;
        }

        GUILayout.EndArea();
    }

    /// <summary>
    /// Parses and executes developer console commands.
    /// </summary>
    /// <param name="input">Raw command string input by the developer</param>
    /// <remarks>
    /// Commands are case-insensitive and support parameter passing.
    /// Unknown commands generate warning logs to aid debugging.
    /// </remarks>
    private void HandleCommand(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return;

        // 🔥 Parse input into command + parameters
        string[] parts = input.Trim().Split(' ');
        string cmd = parts[0].ToLowerInvariant();

        Debug.Log("[DEV CONSOLE] Comando ricevuto: " + input);

        switch (cmd)
        {
            case "buff_party":
                CheatBuffParty();
                break;

            case "complete_harmonic_towers":
                CheatCompleteHarmonicTowers();
                break;

            case "mona_crystals":
                CheatGiveMonaLisaCrystals();
                break;

            case "labyrinth_down":
                CheatLabyrinthDown();
                break;

            case "clear_monsters":
                CheatClearMonsters();
                break;

            case "help":
                Debug.Log("Comandi: buff_party, complete_harmonic_towers, mona_crystals, labyrinth_down, clear_monsters, addxp <amount>");
                break;

            case "addxp":
                AddXpAllCommand(parts);
                break;

            default:
                Debug.LogWarning("Comando sconosciuto: " + cmd);
                break;
        }
    }

    // ─────────────────────────────────────────────
    // CHEAT METHODS
    // ─────────────────────────────────────────────

    /// <summary>
    /// Applies substantial stat buffs to all active party members.
    /// Increases HP, agility, strength, magic, and accuracy by 5000 points each.
    /// </summary>
    /// <remarks>
    /// Requires PartyManager.Instance to be available.
    /// Primarily used for testing combat scenarios with overpowered characters.
    /// </remarks>
    private void CheatBuffParty()
    {
        if (PartyManager.Instance == null) return;

        var members = PartyManager.Instance.GetActivePartyMembers();
        if (members == null) return;

        foreach (var m in members)
        {
            m.baseStats.hp += 5000;
            m.baseStats.agility += 5000;
            m.baseStats.strength += 5000;
            m.baseStats.magic += 5000;
            m.baseStats.accuracy += 5000;
        }

        Debug.Log("Buff applicato.");
    }

    /// <summary>
    /// Forces completion of all Harmonic Towers quest objectives using reflection.
    /// Bypasses normal puzzle completion requirements for testing.
    /// </summary>
    /// <remarks>
    /// Uses reflection to access private fields on HarmonicTowersQuest.
    /// Only works if the quest object exists in the current scene.
    /// </remarks>
    private void CheatCompleteHarmonicTowers()
    {
        var quest = Object.FindAnyObjectByType<HarmonicTowersQuest>();
        if (quest == null)
        {
            Debug.LogError("[DEV CONSOLE] HarmonicTowersQuest non trovato nella scena. Sei nel mondo giusto?");
            return;
        }

        // 🔧 Force cheat flags to true, even if they're false in the inspector
        var qType = quest.GetType();
        string[] cheatFields =
        {
            "skipBallTower",
            "skipCodeTower",
            "skipLeverTower",
            "skipWalkTower"
        };

        foreach (string fieldName in cheatFields)
        {
            var field = qType.GetField(fieldName,
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(quest, true);
                Debug.Log($"[DEV CONSOLE] Impostato {fieldName} = true");
            }
            else
            {
                Debug.LogWarning($"[DEV CONSOLE] Campo {fieldName} non trovato su HarmonicTowersQuest");
            }
        }

        // 🔧 Now apply cheats as intended by the script
        quest.ForceApplyCheatsNow();
        Debug.Log("[DEV CONSOLE] Richiamato ForceApplyCheatsNow() sulle Torri Armoniche.");
    }

    /// <summary>
    /// Adds all Mona Lisa crystal fragments to player inventory using prefab instantiation.
    /// Uses reflection to call protected BasePickable methods for proper item creation.
    /// </summary>
    /// <remarks>
    /// Requires all six fragment prefabs to be assigned in the inspector.
    /// Mimics normal pickup behavior to ensure item consistency.
    /// </remarks>
    private void CheatGiveMonaLisaCrystals()
    {
        if (PlayerInventory.Instance == null)
        {
            Debug.LogError("[DEV CONSOLE] PlayerInventory.Instance è null!");
            return;
        }

        GameObject[] prefabs = new GameObject[]
        {
            monaFragmentPrefab1,
            monaFragmentPrefab2,
            monaFragmentPrefab3,
            monaFragmentPrefab4,
            monaFragmentPrefab5,
            monaFragmentPrefab6
        };

        int addedCount = 0;

        // Retrieve the protected CreateInventoryItem() method from BasePickable
        MethodInfo createItemMethod = typeof(BasePickable).GetMethod(
            "CreateInventoryItem",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        if (createItemMethod == null)
        {
            Debug.LogError("[DEV CONSOLE] Impossibile trovare CreateInventoryItem() su BasePickable.");
            return;
        }

        foreach (var prefab in prefabs)
        {
            if (prefab == null)
            {
                Debug.LogWarning("[DEV CONSOLE] Uno dei prefab dei frammenti non è assegnato nell'Inspector.");
                continue;
            }

            BasePickable pickable = prefab.GetComponent<BasePickable>();
            if (pickable == null)
            {
                Debug.LogError($"[DEV CONSOLE] Il prefab {prefab.name} non ha un componente BasePickable.");
                continue;
            }

            // Use the same logic as pickups: create InventoryItem from prefab
            InventoryItem item = createItemMethod.Invoke(pickable, null) as InventoryItem;
            if (item == null)
            {
                Debug.LogError($"[DEV CONSOLE] CreateInventoryItem() su {prefab.name} ha restituito null.");
                continue;
            }

            PlayerInventory.Instance.AddItem(item);
            Debug.Log($"[DEV CONSOLE] Aggiunto frammento in inventario da prefab: {prefab.name} -> {item.itemName} (ID: {item.itemID})");
            addedCount++;
        }

        Debug.Log($"[DEV CONSOLE] Aggiunti {addedCount} frammenti della Monna Lisa all'inventario tramite prefab.");
    }

    /// <summary>
    /// Resets labyrinth depth to -9 for testing progression mechanics.
    /// </summary>
    /// <remarks>
    /// Requires LabyrinthQuest to be present in the current scene.
    /// Used for testing specific dungeon levels.
    /// </remarks>
    private void CheatLabyrinthDown()
    {
        var q = Object.FindAnyObjectByType<LabyrinthQuest>();
        if (q == null) return;

        q.DebugResetLabyrinthDown();
        Debug.Log("Labirinto riportato a -9.");
    }

    /// <summary>
    /// Disables all monsters/enemies in the current scene for safe testing.
    /// Searches for "Monsters" or "Enemies" GameObject, then falls back to tag search.
    /// </summary>
    /// <remarks>
    /// Useful for testing environment navigation without combat interruptions.
    /// </remarks>
    private void CheatClearMonsters()
    {
        GameObject monsters = GameObject.Find("Monsters");
        if (monsters == null) monsters = GameObject.Find("Enemies");

        if (monsters != null)
        {
            monsters.SetActive(false);
            Debug.Log("Mostri disattivati.");
            return;
        }

        var enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (var e in enemies) e.SetActive(false);

        Debug.Log("Nemici disattivati.");
    }

    /// <summary>
    /// Adds experience points to all unlocked characters in the party.
    /// </summary>
    /// <param name="parts">Command parameters array, expecting ["addxp", "amount"]</param>
    /// <remarks>
    /// Requires PartyManager.Instance to be available.
    /// Amount parameter must be a valid integer.
    /// </remarks>
    private void AddXpAllCommand(string[] parts)
    {
        if (parts.Length < 2)
        {
            Debug.Log("[DEV CONSOLE] Uso corretto: addxp <amount>");
            return;
        }

        if (!int.TryParse(parts[1], out int amount))
        {
            Debug.LogWarning("[DEV CONSOLE] L'amount deve essere un numero.");
            return;
        }

        if (PartyManager.Instance == null)
        {
            Debug.LogError("[DEV CONSOLE] PartyManager non trovato.");
            return;
        }

        int count = 0;

        foreach (var character in PartyManager.Instance.allCharacters)
        {
            if (character.isUnlocked)
            {
                PartyManager.Instance.AddExperienceToCharacter(character.characterSlot, amount);
                count++;
            }
        }

        Debug.Log($"[DEV CONSOLE] Aggiunti {amount} XP a {count} personaggi sbloccati.");
    }
}