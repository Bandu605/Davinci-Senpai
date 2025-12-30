// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/ChestEvents.cs
// Version: betha 1.0.1
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

public static class ChestEvents
{
    public static System.Action<string, string> OnChestOpened; // chestID, questID
    public static System.Action<string, string> OnChestUnlocked; // chestID, questID

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetEvents()
    {
        OnChestOpened = null;
        OnChestUnlocked = null;
    }
}