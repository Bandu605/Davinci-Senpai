using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EnemyPartyManager : MonoBehaviour
{
    public static EnemyPartyManager Instance { get; private set; }

    [Header("Summonable Enemies")]
    [Tooltip("A list of all EnemySO assets that can be summoned during battle.")]
    public List<EnemySO> summonableEnemies;

    private static readonly List<EnemyData> nextBattleParty = new List<EnemyData>();
    private const string EnemyResourcePath = "Enemies/";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public static void AddEnemyToParty(EnemyCharacter enemyType)
    {
        EnemySO enemySO = Resources.Load<EnemySO>(EnemyResourcePath + enemyType.ToString());

        if (enemySO == null)
        {
            Debug.LogError($"Could not load EnemySO for '{enemyType}'. Make sure an asset named '{enemyType}.asset' exists in '{EnemyResourcePath}'.");
            return;
        }

        if (enemySO.baseStats == null || enemySO.baseStats.Count == 0)
        {
            Debug.LogError($"EnemySO '{enemySO.name}' has no base stats defined! Enemy will not be added.");
            return;
        }

        // --- DEFINITIVE FIX: Clamp level to available stats ---
        int levelIndex = enemySO.level - 1;
        
        if (levelIndex >= enemySO.baseStats.Count)
        {
            Debug.LogWarning($"EnemySO '{enemySO.name}' is set to Level {enemySO.level}, but only has {enemySO.baseStats.Count} stat entries. Using max available level ({enemySO.baseStats.Count}).");
            levelIndex = enemySO.baseStats.Count - 1;
        }
        else if (levelIndex < 0)
        {
            Debug.LogWarning($"EnemySO '{enemySO.name}' has invalid Level {enemySO.level}. Defaulting to Level 1.");
            levelIndex = 0;
        }
        // -----------------------------------------------------

        if (enemySO.enemyPrefab == null)
        {
            Debug.LogError($"EnemySO '{enemySO.name}' is missing its prefab reference. Enemy will not be added.");
            return;
        }

        var newEnemy = new EnemyData
        {
            enemyCharacter = enemySO.enemyType,
            enemyName = enemySO.enemyName,
            level = levelIndex + 1, // Store the actual level being used
            baseStats = enemySO.baseStats[levelIndex].Clone(),
            enemyAbilities = new List<AbilityData>(enemySO.abilities),
            prefab = enemySO.enemyPrefab
        };

        nextBattleParty.Add(newEnemy);
    }

    public static List<EnemyData> GetEnemyParty()
    {
        return nextBattleParty;
    }

    public static void ClearParty()
    {
        nextBattleParty.Clear();
    }

    public EnemySO GetSummonableEnemy(string enemyName)
    {
        return summonableEnemies.FirstOrDefault(e => e.enemyName == enemyName);
    }
}
