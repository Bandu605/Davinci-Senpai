// -----------------------------------------------------------------------------------------
// File: Script/LevelSystem/LevelUp/LevelSystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Sistema statico che gestisce:
/// - XP totale per livello
/// - Calcolo del livello a partire dalla XP
/// - Statistiche base per personaggio e livello (HP, AGI, STR, MAG, ACC)
/// </summary>
public static class LevelSystem
{
    // Indice = livello (1..8)
    // Valore = XP totale accumulata necessaria per ARRIVARE a quel livello
    // Tabella dal PDF:
    // 1 -> 0
    // 2 -> 100
    // 3 -> 300
    // 4 -> 650
    // 5 -> 1200
    // 6 -> 2000
    // 7 -> 3100
    // 8 -> 4600
    private static readonly int[] totalXpPerLevel =
    {
        0,    // [0] non usato
        0,    // level 1
        100,  // level 2
        300,  // level 3
        650,  // level 4
        1200, // level 5
        2000, // level 6
        3100, // level 7
        4600  // level 8
    };

    /// <summary>
    /// Restituisce il livello corrispondente a una certa XP totale.
    /// Se la XP supera il livello max, ritorna comunque 8.
    /// </summary>
    public static int GetLevelFromXp(int totalXp)
    {
        if (totalXp <= 0)
            return 1;

        // Scorriamo dal livello più alto verso il basso
        for (int level = 8; level >= 1; level--)
        {
            if (totalXp >= totalXpPerLevel[level])
                return level;
        }

        return 1;
    }

    /// <summary>
    /// XP totale necessaria per un livello specifico.
    /// </summary>
    public static int GetTotalXpForLevel(int level)
    {
        level = Mathf.Clamp(level, 1, 8);
        return totalXpPerLevel[level];
    }

    /// <summary>
    /// Restituisce le statistiche base PER LIVELLO per ogni personaggio giocabile.
    /// I dati vengono dal PDF, tabelle "Character Sheets and Progressions (Levels 1-8)".
    /// </summary>
    public static CharacterStats GetBaseStats(CharacterSlot slot, int level)
    {
        level = Mathf.Clamp(level, 1, 8);

        switch (slot)
        {
            case CharacterSlot.Monna_Lisa:
                return GetMonnaLisaStats(level);
            case CharacterSlot.Shito:
                return GetShitoStats(level);
            case CharacterSlot.Musician:
                return GetMusicoStats(level);
            case CharacterSlot.Lady_with_Ermine:
                return GetLadyWithErmineStats(level);
            case CharacterSlot.Vitruvian_Man:
                return GetVitruvianStats(level);

            // Se in futuro aggiungi altri personaggi, puoi gestirli qui
            default:
                Debug.LogWarning($"⚠️ LevelSystem.GetBaseStats: nessuna tabella definita per {slot}. Ritorno stats vuote.");
                return new CharacterStats();
        }
    }

    // =======================================================
    //  MONNA LISA (Esoteric Mage)
    //  Tabella dal PDF:
    //  Level HP   AGI STR MAG ACC
    //  1     300  20   5   25  20
    //  2     450  25   5   35  25
    //  3     650  30   5   45  30
    //  4     850  35   5   55  35
    //  5     1050 40   5   65  40
    //  6     1250 45   5   75  45
    //  7     1450 50   5   85  50
    //  8     1650 55   5   95  55
    // =======================================================
    private static CharacterStats GetMonnaLisaStats(int level)
    {
        switch (level)
        {
            case 1: return new CharacterStats(300, 20, 5, 25, 20);
            case 2: return new CharacterStats(450, 25, 5, 35, 25);
            case 3: return new CharacterStats(650, 30, 5, 45, 30);
            case 4: return new CharacterStats(850, 35, 5, 55, 35);
            case 5: return new CharacterStats(1050, 40, 5, 65, 40);
            case 6: return new CharacterStats(1250, 45, 5, 75, 45);
            case 7: return new CharacterStats(1450, 50, 5, 85, 50);
            case 8: return new CharacterStats(1650, 55, 5, 95, 55);
        }
        return new CharacterStats();
    }

    // =======================================================
    //  SHITO (Combat Artist)
    //  Level HP   AGI STR MAG ACC
    //  1     350  25  20   5  30
    //  2     500  30  25   5  40
    //  3     700  35  30   5  50
    //  4     900  40  35   5  60
    //  5     1100 45  40   5  70
    //  6     1300 50  45   5  80
    //  7     1500 55  50   5  90
    //  8     1700 60  55   5  95
    // =======================================================
    private static CharacterStats GetShitoStats(int level)
    {
        switch (level)
        {
            case 1: return new CharacterStats(350, 25, 20, 5, 30);
            case 2: return new CharacterStats(500, 30, 25, 5, 40);
            case 3: return new CharacterStats(700, 35, 30, 5, 50);
            case 4: return new CharacterStats(900, 40, 35, 5, 60);
            case 5: return new CharacterStats(1100, 45, 40, 5, 70);
            case 6: return new CharacterStats(1300, 50, 45, 5, 80);
            case 7: return new CharacterStats(1500, 55, 50, 5, 90);
            case 8: return new CharacterStats(1700, 60, 55, 5, 95);
        }
        return new CharacterStats();
    }

    // =======================================================
    //  MUSICO (Rhythm Support)
    //  Level HP   AGI STR MAG ACC
    //  1     300  35  12  12  25
    //  2     430  42  14  14  30
    //  3     580  49  16  16  35
    //  4     750  56  18  18  40
    //  5     920  63  20  20  45
    //  6     1100 70  22  22  50
    //  7     1300 77  24  24  55
    //  8     1500 84  26  26  60
    // =======================================================
    private static CharacterStats GetMusicoStats(int level)
    {
        switch (level)
        {
            case 1: return new CharacterStats(300, 35, 12, 12, 25);
            case 2: return new CharacterStats(430, 42, 14, 14, 30);
            case 3: return new CharacterStats(580, 49, 16, 16, 35);
            case 4: return new CharacterStats(750, 56, 18, 18, 40);
            case 5: return new CharacterStats(920, 63, 20, 20, 45);
            case 6: return new CharacterStats(1100, 70, 22, 22, 50);
            case 7: return new CharacterStats(1300, 77, 24, 24, 55);
            case 8: return new CharacterStats(1500, 84, 26, 26, 60);
        }
        return new CharacterStats();
    }

    // =======================================================
    //  LADY WITH AN ERMINE (Agility and Counterattack)
    //  Level HP   AGI STR MAG ACC
    //  1     320  28  18   8  30
    //  2     450  34  22   8  38
    //  3     600  40  26   8  46
    //  4     770  46  30   8  54
    //  5     940  52  34   8  62
    //  6     1120 58  38   8  70
    //  7     1320 64  42   8  78
    //  8     1520 70  46   8  86
    // =======================================================
    private static CharacterStats GetLadyWithErmineStats(int level)
    {
        switch (level)
        {
            case 1: return new CharacterStats(320, 28, 18, 8, 30);
            case 2: return new CharacterStats(450, 34, 22, 8, 38);
            case 3: return new CharacterStats(600, 40, 26, 8, 46);
            case 4: return new CharacterStats(770, 46, 30, 8, 54);
            case 5: return new CharacterStats(940, 52, 34, 8, 62);
            case 6: return new CharacterStats(1120, 58, 38, 8, 70);
            case 7: return new CharacterStats(1320, 64, 42, 8, 78);
            case 8: return new CharacterStats(1520, 70, 46, 8, 86);
        }
        return new CharacterStats();
    }

    // =======================================================
    //  VITRUVIAN MAN (Brute Force)
    //  Level HP   AGI STR MAG ACC
    //  1     450  8   28   2  15
    //  2     600  9   36   2  17
    //  3     800  10  45   2  19
    //  4     1000 11  55   2  21
    //  5     1250 12  66   2  23
    //  6     1500 13  78   2  25
    //  7     1800 14  91   2  27
    //  8     2100 15 100   2  30
    // =======================================================
    private static CharacterStats GetVitruvianStats(int level)
    {
        switch (level)
        {
            case 1: return new CharacterStats(450, 8, 28, 2, 15);
            case 2: return new CharacterStats(600, 9, 36, 2, 17);
            case 3: return new CharacterStats(800, 10, 45, 2, 19);
            case 4: return new CharacterStats(1000, 11, 55, 2, 21);
            case 5: return new CharacterStats(1250, 12, 66, 2, 23);
            case 6: return new CharacterStats(1500, 13, 78, 2, 25);
            case 7: return new CharacterStats(1800, 14, 91, 2, 27);
            case 8: return new CharacterStats(2100, 15, 100, 2, 30);
        }
        return new CharacterStats();
    }
}
