using UnityEngine;
using System.Collections.Generic;


[System.Serializable]
public class EnemyData
{
    public EnemyCharacter enemyCharacter;
    public string enemyName;
    public int level = 1;
    public Sprite portrait;
    public CharacterStats baseStats;
    public List<AbilityData> enemyAbilities = new List<AbilityData>();
    
    // --- NEW FIELD ---
    // This will hold the reference to the prefab for this specific enemy instance.
    public GameObject prefab;
    // ---

    // Total stats 
    public CharacterStats TotalStats => baseStats;
}
