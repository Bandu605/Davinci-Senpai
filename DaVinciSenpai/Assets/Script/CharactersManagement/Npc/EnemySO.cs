using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A ScriptableObject that defines the static properties of a specific enemy type.
/// Create one asset for each type of enemy (e.g., "Goblin.asset", "Orc.asset").
/// </summary>
[CreateAssetMenu(fileName = "NewEnemy", menuName = "Enemies/Enemy Definition")]
public class EnemySO : ScriptableObject
{
    [Header("Enemy Identity")]
    public EnemyCharacter enemyType;
    public string enemyName;
    public GameObject enemyPrefab;

    // --- REMOVED: The portrait is now loaded dynamically by name ---

    [Header("Base Properties")]
    public int level = 1;
    public List<CharacterStats> baseStats;
    public List<AbilityData> abilities;
}
