// -----------------------------------------------------------------------------------------
// File: Script/LevelSystem/RuntimeHooks/LevelSystemHooks.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Utility di debug per testare il LevelSystem da Inspector.
/// NON è usato in gameplay, serve solo per controllare che XP/Level funzionino.
/// </summary>
public class LevelSystemHooks : MonoBehaviour
{
	[Header("Debug XP")]
	[Tooltip("XP totale da usare per il test")]
	public int debugXp = 0;

	[ContextMenu("LEVEL SYSTEM / Test XP → Level")]
	private void TestXpToLevel()
	{
		int level = LevelSystem.GetLevelFromXp(debugXp);

		// Calcoliamo quanta XP manca al prossimo livello (se esiste)
		int xpToNext = 0;
		int nextLevel = level + 1;

		if (nextLevel <= 8) // livello massimo = 8
		{
			int nextLevelTotalXp = LevelSystem.GetTotalXpForLevel(nextLevel);
			xpToNext = Mathf.Max(0, nextLevelTotalXp - debugXp);
		}

		Debug.Log(
			$"[LEVEL SYSTEM] XP = {debugXp} → Level = {level}, " +
			$"XP mancante per prossimo livello = {xpToNext}"
		);
	}

	[ContextMenu("LEVEL SYSTEM / Stampa tabella livelli")]
	private void PrintLevelTable()
	{
		string msg = "[LEVEL SYSTEM] Tabella livelli (XP totale richiesta):\n";
		for (int lvl = 1; lvl <= 8; lvl++)
		{
			int xp = LevelSystem.GetTotalXpForLevel(lvl);
			msg += $" - Level {lvl}: {xp} XP totali\n";
		}

		Debug.Log(msg);
	}
}
