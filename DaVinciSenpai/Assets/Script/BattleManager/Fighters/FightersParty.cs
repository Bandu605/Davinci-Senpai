// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Fighters/FighterParty.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;

/// <summary>
/// Static class that holds the active party of fighters for the battle system.
/// Provides global access to the list of fighters currently in the party.
/// </summary>
public static class FightersParty
{
    /// <summary>
    /// List containing all active fighters in the current party.
    /// </summary>
    public static List<Fighter> Fighters;
}