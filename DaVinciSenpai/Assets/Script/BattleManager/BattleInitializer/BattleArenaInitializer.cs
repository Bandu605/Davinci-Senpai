// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleArenaInitializer.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections;
using System.Collections.Generic;
using BattleSystem;
using UnityEngine;

/// <summary>
/// Initializes the battle arena by spawning hero and enemy characters,
/// setting up camera, and starting the battle logic.
/// Handles positioning and instantiation of all combat participants.
/// </summary>
public class BattleArenaInitializer : MonoBehaviour
{
    // ===== SCENE CONFIGURATION =====

    [Header("Scene Configuration")]
    public string battleCameraName = "MainCamera";            // Name of the camera GameObject to use for battle
    public Color battleBackgroundColor = Color.black;        // Background color for the battle camera
    public string spawnCenterObjectName = "BattleCenterPlaceholder";  // GameObject marking battle center point

    [Header("Hero Spawning Config")]
    public string characterPrefabPath = "BattleCharacters/"; // Resource path for hero prefabs
    public string heroFallbackPrefabName = "ShitoBackup";    // Fallback prefab if specific hero prefab not found

    private Vector3 spawnCenter; // World position of the battle center

    /// <summary>
    /// Starts battle initialization routine on scene start.
    /// </summary>
    private void Start()
    {
        StartCoroutine(InitializeBattleRoutine());
    }

    // ===== MAIN INITIALIZATION ROUTINE =====

    /// <summary>
    /// Coroutine that initializes the entire battle scene.
    /// Waits one frame for other scripts, finds spawn center, spawns heroes/enemies,
    /// starts battle manager, and positions camera.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution</returns>
    private IEnumerator InitializeBattleRoutine()
    {
        // Wait one frame to ensure all other scripts have run their Awake() methods
        yield return null;

        // Find battle center position
        GameObject centerObject = GameObject.Find(spawnCenterObjectName);
        spawnCenter = centerObject != null ? centerObject.transform.position : Vector3.zero;

        // Get hero and enemy data
        List<CharacterData> heroesToSpawn = TemporarySceneManager.Instance?.PartyToSpawn;
        List<EnemyData> enemiesToSpawn = EnemyPartyManager.GetEnemyParty();

        // Validate hero data
        if (heroesToSpawn == null || heroesToSpawn.Count == 0)
        {
            Debug.LogError("No heroes to spawn!");
            yield break;
        }

        // Validate enemy data
        if (enemiesToSpawn == null || enemiesToSpawn.Count == 0)
        {
            Debug.LogError("No enemies to spawn!");
            yield break;
        }

        // Spawn heroes and enemies
        List<IFighter> liveHeroes = SpawnHeroes(heroesToSpawn);
        List<IFighter> liveEnemies = SpawnEnemies(enemiesToSpawn);

        // Start battle logic
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.InitializeBattle(liveHeroes, liveEnemies);
        }
        else
        {
            Debug.LogError("BattleManager not found! Cannot start battle logic.");
            yield break;
        }

        // Set up battle camera
        PositionCamera();
    }

    // ===== HERO SPAWNING =====

    /// <summary>
    /// Spawns hero characters based on CharacterData list.
    /// Loads prefabs from Resources, positions them in formation, and initializes Hero components.
    /// </summary>
    /// <param name="heroesToSpawn">List of CharacterData containing hero information</param>
    /// <returns>List of spawned heroes as IFighter interfaces</returns>
    private List<IFighter> SpawnHeroes(List<CharacterData> heroesToSpawn)
    {
        List<IFighter> spawnedFighters = new List<IFighter>();

        // Hero formation start position (left of center)
        Vector3 startPosition = spawnCenter + new Vector3(-2.5f, 0, 0);

        // Horizontal spacing between heroes
        Vector3 positionOffset = new Vector3(-1.5f, 0, 0);

        for (int i = 0; i < heroesToSpawn.Count; i++)
        {
            CharacterData heroData = heroesToSpawn[i];

            // Build prefab path from character slot
            string specificPath = characterPrefabPath + heroData.characterSlot.ToString().Replace("_", " ");
            GameObject prefabToSpawn =
                Resources.Load<GameObject>(specificPath) ??
                Resources.Load<GameObject>(characterPrefabPath + heroFallbackPrefabName);

            // Calculate spawn position with offset
            Vector3 spawnPosition = startPosition + (positionOffset * i);

            // Add Z offset for staggered formation
            spawnPosition.z += (i % 2 == 0 ? 0 : 1.5f);

            // Instantiate and configure hero GameObject
            GameObject instance = Instantiate(prefabToSpawn ?? new GameObject(), spawnPosition, Quaternion.identity);
            instance.name = heroData.characterName;

            // Make hero face battle center
            instance.transform.LookAt(new Vector3(spawnCenter.x, instance.transform.position.y, spawnCenter.z));

            // Add and initialize Hero component
            Hero heroComponent = instance.AddComponent<Hero>();
            heroComponent.Initialize(heroData);
            spawnedFighters.Add(heroComponent);
        }

        return spawnedFighters;
    }

    // ===== ENEMY SPAWNING =====

    /// <summary>
    /// Spawns enemy characters based on EnemyData list.
    /// Instantiates enemy prefabs, positions them in formation, and initializes Enemy components.
    /// </summary>
    /// <param name="enemiesToSpawn">List of EnemyData containing enemy information</param>
    /// <returns>List of spawned enemies as IFighter interfaces</returns>
    private List<IFighter> SpawnEnemies(List<EnemyData> enemiesToSpawn)
    {
        List<IFighter> spawnedFighters = new List<IFighter>();

        // Enemy formation start position (right of center)
        Vector3 startPosition = spawnCenter + new Vector3(6, 0, 0);

        // Z offsets for first three enemies
        Vector3[] zOffsets = { Vector3.zero, new Vector3(0, 0, 3), new Vector3(0, 0, -3) };

        for (int i = 0; i < enemiesToSpawn.Count; i++)
        {
            EnemyData enemyData = enemiesToSpawn[i];

            // Validate enemy prefab
            if (enemyData.prefab == null)
            {
                Debug.LogError($"EnemyData for '{enemyData.enemyName}' is missing its prefab. Skipping spawn.");
                continue;
            }

            // Calculate spawn position
            Vector3 spawnPosition = startPosition;
            spawnPosition.y = spawnCenter.y;

            // Position enemies in formation
            if (i < zOffsets.Length)
                spawnPosition += zOffsets[i];
            else
            {
                // Second row positioning for more than 3 enemies
                spawnPosition.x += 1.5f; // Move back for second row
                spawnPosition.z += (i % 2 == 0 ? 1.5f : -1.5f); // Alternate right/left
            }

            Debug.Log($"trying to load {enemyData.enemyName}");

            // Instantiate and configure enemy GameObject
            GameObject instance = Instantiate(enemyData.prefab, spawnPosition, Quaternion.identity);
            instance.name = enemyData.enemyName;

            // Make enemy face battle center
            instance.transform.LookAt(new Vector3(spawnCenter.x, instance.transform.position.y, spawnCenter.z));

            // Add and initialize Enemy component
            Enemy enemyComponent = instance.AddComponent<Enemy>();
            enemyComponent.Initialize(enemyData);
            spawnedFighters.Add(enemyComponent);
        }

        return spawnedFighters;
    }

    // ===== CAMERA SETUP =====

    /// <summary>
    /// Positions and configures the battle camera.
    /// Sets camera depth, background color, and positions it to overview the battle arena.
    /// </summary>
    private void PositionCamera()
    {
        // Find camera GameObject
        GameObject cameraGO = GameObject.Find(battleCameraName);
        if (cameraGO == null) return;

        // Get Camera component
        Camera battleCamera = cameraGO.GetComponent<Camera>();
        if (battleCamera == null) return;

        // Configure camera settings
        battleCamera.depth = 50; // High depth to ensure it renders on top
        battleCamera.clearFlags = CameraClearFlags.SolidColor;
        battleCamera.backgroundColor = battleBackgroundColor;

        // Position camera above and behind battle center
        Vector3 cameraPosition = spawnCenter + new Vector3(0, 6, -15);
        Vector3 lookAtPoint = spawnCenter;

        battleCamera.transform.position = cameraPosition;
        battleCamera.transform.LookAt(lookAtPoint);
    }
}