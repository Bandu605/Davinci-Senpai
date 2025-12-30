// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleData.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;

/// <summary>
/// Static data container for battle-related information that needs to be shared
/// between different battle systems and scenes. Primarily used to pass party data
/// from exploration to battle scenes.
/// </summary>
public static class BattleData
{
    /// <summary>
    /// List of character data representing the player's party to spawn in battle.
    /// This property is typically set before transitioning to a battle scene
    /// and read by the battle initialization system.
    /// </summary>
    public static List<CharacterData> PartyToSpawn { get; set; }
}