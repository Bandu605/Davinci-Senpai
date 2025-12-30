// -----------------------------------------------------------------------------------------
// File: Script/Inventory/Utils/ItemIdRules.cs
// Version: beta 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

namespace InventorySystem.Utils
{
    /// <summary>
    /// Regole centrali sugli ID degli item.
    /// Qui decidiamo cosa è consumabile, ecc.
    /// </summary>
    public static class ItemIdRules
    {
        /// <summary>
        /// ✅ REGOLA CERTA: tutti i consumabili hanno itemID che inizia con 4
        /// Implementazione robusta per int: 4000-4999.
        /// </summary>
        public static bool IsConsumable(int itemId)
        {
            return itemId >= 4000 && itemId < 5000;
        }

        /// <summary>
        /// Variante string (se mai ti serve)
        /// </summary>
        public static bool IsConsumable(string itemIdString)
        {
            if (string.IsNullOrEmpty(itemIdString)) return false;
            return itemIdString[0] == '4';
        }

        /// <summary>
        /// Helper di debug, non essenziale.
        /// </summary>
        public static string Describe(int itemId)
        {
            if (IsConsumable(itemId)) return $"Consumable (ID:{itemId})";
            return $"Non-consumable (ID:{itemId})";
        }
    }
}
