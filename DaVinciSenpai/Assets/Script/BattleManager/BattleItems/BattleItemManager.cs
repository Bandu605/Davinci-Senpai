// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleItems/BattleItemManager.cs
// Version: beta 1.1.3
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using InventorySystem.Utils; // ✅ ItemIdRules
using BattleSystem.UI;

namespace BattleSystem
{
    // =========================================================================
    // BATTLE ITEM MANAGER
    // =========================================================================

    /// <summary>
    /// Battle-only consumables adapter.
    /// Manages runtime creation of potion items without requiring prefabs in Resources.
    /// Creates PotionItem either as MonoBehaviour runtime objects or via Activator.
    /// 
    /// UI expects:
    /// - availablePotions : List<PotionItem>
    /// - GetQuantity(PotionItem)
    /// - ConsumePotion(PotionItem)
    /// </summary>
    public class BattleItemManager : MonoBehaviour
    {
        // ============================
        // SINGLETON PATTERN
        // ============================

        /// <summary>
        /// Singleton instance for global access to battle item management
        /// </summary>
        public static BattleItemManager Instance { get; private set; }

        // ============================
        // DEBUG SETTINGS
        // ============================

        [Header("Debug")]
        [SerializeField] private bool verboseLogs = true; // Controls debug message output

        // ============================
        // PUBLIC FIELDS (UI ACCESSIBLE)
        // ============================

        /// <summary>
        /// List of available potions for UI consumption
        /// </summary>
        [NonSerialized] public List<PotionItem> availablePotions = new List<PotionItem>();

        // ============================
        // PRIVATE FIELDS
        // ============================

        // ItemID -> quantity mapping
        private readonly Dictionary<int, int> _qtyByItemId = new Dictionary<int, int>();

        // ItemID -> runtime PotionItem object mapping
        private readonly Dictionary<int, PotionItem> _runtimePotionById = new Dictionary<int, PotionItem>();

        // ItemID -> runtime GameObject (only if PotionItem is MonoBehaviour)
        private readonly Dictionary<int, GameObject> _runtimeGoById = new Dictionary<int, GameObject>();

        // ============================
        // INITIALIZATION
        // ============================

        /// <summary>
        /// Initializes singleton instance and makes manager persistent across scenes
        /// </summary>
        private void Awake()
        {
            // Singleton pattern implementation
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Log("✅ BattleItemManager ready (singleton).");
        }

        /// <summary>
        /// Cleans up runtime GameObjects when manager is destroyed
        /// </summary>
        private void OnDestroy()
        {
            // Cleanup runtime GOs if manager gets destroyed
            foreach (var kv in _runtimeGoById)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _runtimeGoById.Clear();
            _runtimePotionById.Clear();
        }

        // =====================================================================
        // PUBLIC API (UI REQUIRED METHODS)
        // =====================================================================

        /// <summary>
        /// Rebuilds potion list from player inventory using reflection
        /// </summary>
        public void RebuildFromPlayerInventory()
        {
            availablePotions.Clear();
            // 🔴 DON'T CLEAR _qtyByItemId here! Maintain current quantities
            // _qtyByItemId.Clear(); // REMOVE THIS LINE!

            var inv = GetPlayerInventoryInstance();
            if (inv == null)
            {
                LogError("❌ PlayerInventory.Instance is NULL (or not found).");
                return;
            }

            var inventoryItems = ExtractInventoryItems(inv); // IEnumerable<object>
            if (inventoryItems == null)
            {
                LogError("❌ Cannot extract items from PlayerInventory (reflection failed).");
                return;
            }

            int total = 0;
            int consumables = 0;

            foreach (var it in inventoryItems)
            {
                if (it == null) continue;
                total++;

                int id = ExtractItemId(it);
                if (id <= 0) continue;

                bool isConsumable;
                try { isConsumable = ItemIdRules.IsConsumable(id); }
                catch { isConsumable = (id >= 4000 && id < 5000); }

                if (!isConsumable) continue;

                int stack = Mathf.Max(1, ExtractStackCount(it));
                consumables++;

                // 🔴 Update quantity only if doesn't exist, don't overwrite if it's 0
                if (!_qtyByItemId.ContainsKey(id))
                {
                    _qtyByItemId[id] = stack;
                }
                else
                {
                    // If already exists, update only if greater than 0
                    if (_qtyByItemId[id] <= 0)
                    {
                        _qtyByItemId[id] = stack; // Takes updated quantity from inventory
                    }
                }

                // 🔴 Create/update runtime PotionItem ONLY if quantity > 0
                if (_qtyByItemId[id] > 0)
                {
                    var runtimePotion = GetOrCreateRuntimePotionFromInventoryItem(it, id);
                    if (runtimePotion != null && !availablePotions.Contains(runtimePotion))
                        availablePotions.Add(runtimePotion);
                }
            }

            // 🔴 Remove any PotionItem with quantity 0
            availablePotions.RemoveAll(p =>
            {
                if (p == null) return true;
                int id = GetPotionItemId(p);
                return !_qtyByItemId.ContainsKey(id) || _qtyByItemId[id] <= 0;
            });

            // Stable order by itemID
            availablePotions = availablePotions.OrderBy(p => p != null ? GetPotionItemId(p) : int.MaxValue).ToList();

            Log($"🎒 [BattleItemManager] Rebuild done. totalItemsRead:{total} consumableEntries:{consumables} availablePotions:{availablePotions.Count}");
        }

        /// <summary>
        /// Gets quantity of a specific potion item
        /// </summary>
        /// <param name="item">PotionItem to check quantity for</param>
        /// <returns>Quantity of the item (0 if not found)</returns>
        public int GetQuantity(PotionItem item)
        {
            if (item == null) return 0;

            int id = GetPotionItemId(item);
            if (id <= 0) return 0;

            return _qtyByItemId.TryGetValue(id, out int q) ? q : 0;
        }

        /// <summary>
        /// Consumes one unit of a potion item
        /// Updates quantities and removes item if quantity reaches 0
        /// </summary>
        /// <param name="item">PotionItem to consume</param>
        public void ConsumePotion(PotionItem item)
        {
            if (item == null) return;

            int id = GetPotionItemId(item);
            if (id <= 0)
            {
                LogError("❌ ConsumePotion: itemID<=0 on PotionItem (or not found via reflection).");
                return;
            }

            if (!_qtyByItemId.ContainsKey(id) || _qtyByItemId[id] <= 0)
            {
                LogWarning($"⚠️ ConsumePotion: qty already 0 for ID:{id}.");
                return;
            }

            _qtyByItemId[id] -= 1;
            Log($"🧪 [BATTLE] Consumed 1x {GetPotionItemName(item)} (ID:{id}). NewQty={_qtyByItemId[id]}");

            if (_qtyByItemId[id] <= 0)
            {
                _qtyByItemId[id] = 0;
                availablePotions.Remove(item);

                // ✅ ADD THIS LINE: Notify UI that an item has been removed
                NotifyUIItemRemoved();
            }

            // Try to also consume from the real inventory
            TryConsumeFromPlayerInventory(id, 1);
        }

        // =====================================================================
        // UI NOTIFICATION
        // =====================================================================

        /// <summary>
        /// Notifies UI controller to refresh the item list
        /// </summary>
        private void NotifyUIItemRemoved()
        {
            // Find UI Controller and force refresh
            var uiController = BattleCombatUIController.Instance;
            if (uiController != null)
            {
                // Use the ForceRefreshCurrentList method already implemented
                uiController.ForceRefreshCurrentList();
                Log("✅ UI notified of item change.");
            }
            else
            {
                LogWarning("⚠️ UI Controller not found to notify item removal.");
            }
        }

        // =====================================================================
        // RUNTIME POTION CREATION (NO PREFABS)
        // =====================================================================

        /// <summary>
        /// Gets existing or creates new runtime PotionItem from inventory item
        /// </summary>
        /// <param name="inventoryItem">Source inventory item object</param>
        /// <param name="itemId">Item ID</param>
        /// <returns>Runtime PotionItem instance</returns>
        private PotionItem GetOrCreateRuntimePotionFromInventoryItem(object inventoryItem, int itemId)
        {
            if (_runtimePotionById.TryGetValue(itemId, out var existing) && existing != null)
            {
                FillPotionFromInventoryItem(existing, inventoryItem, itemId);
                return existing;
            }

            PotionItem p = CreateRuntimePotionItem(itemId);
            if (p == null)
            {
                LogError($"❌ Cannot create runtime PotionItem for ID:{itemId}. (PotionItem is not MonoBehaviour and has no default ctor?)");
                return null;
            }

            FillPotionFromInventoryItem(p, inventoryItem, itemId);
            _runtimePotionById[itemId] = p;

            return p;
        }

        /// <summary>
        /// Creates runtime PotionItem based on its type (MonoBehaviour or plain class)
        /// </summary>
        /// <param name="itemId">Item ID for naming</param>
        /// <returns>Created PotionItem instance</returns>
        private PotionItem CreateRuntimePotionItem(int itemId)
        {
            var potionType = typeof(PotionItem);

            // Case 1: PotionItem is MonoBehaviour -> create GO + AddComponent
            if (typeof(MonoBehaviour).IsAssignableFrom(potionType))
            {
                if (_runtimeGoById.TryGetValue(itemId, out var existingGo) && existingGo != null)
                {
                    var existingComp = existingGo.GetComponent<PotionItem>();
                    if (existingComp != null) return existingComp;
                }

                var go = new GameObject($"RuntimePotionItem_{itemId}");
                go.hideFlags = HideFlags.HideAndDontSave;
                go.transform.SetParent(this.transform, false);

                var comp = go.AddComponent<PotionItem>();
                _runtimeGoById[itemId] = go;
                return comp;
            }

            // Case 2: PotionItem is plain class -> try Activator
            try
            {
                return (PotionItem)Activator.CreateInstance(potionType);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Fills PotionItem properties from inventory item using reflection
        /// </summary>
        /// <param name="p">Target PotionItem to fill</param>
        /// <param name="inventoryItem">Source inventory item</param>
        /// <param name="itemId">Item ID</param>
        private void FillPotionFromInventoryItem(PotionItem p, object inventoryItem, int itemId)
        {
            if (p == null || inventoryItem == null) return;

            // itemID
            SetPotionInt(p, itemId, "itemID", "ItemID", "id", "ID");

            // Name
            string name =
                ExtractString(inventoryItem, "itemName", "ItemName", "name", "Name", "displayName", "DisplayName")
                ?? $"Item {itemId}";
            SetPotionString(p, name, "itemName", "ItemName", "name", "Name", "displayName", "DisplayName");

            // Description (possible different names)
            string desc =
                ExtractString(inventoryItem, "description", "Description", "itemDescription", "ItemDescription", "desc", "Desc")
                ?? "";
            SetPotionString(p, desc, "description", "Description", "itemDescription", "ItemDescription", "desc", "Desc");

            // Icon
            var iconObj = ExtractObject(inventoryItem, "itemIcon", "ItemIcon", "icon", "Icon");
            if (iconObj is Sprite sp)
                SetPotionObject(p, sp, "itemIcon", "ItemIcon", "icon", "Icon");

            // Stat modifiers: try direct on your InventoryItem
            float hp = ExtractFloat(inventoryItem, "hpModifier", "HpModifier", "hp", "HP", "health", "Health", "heal", "Heal");
            float str = ExtractFloat(inventoryItem, "strModifier", "StrModifier", "str", "STR", "strength", "Strength");
            float mag = ExtractFloat(inventoryItem, "magModifier", "MagModifier", "mag", "MAG", "magic", "Magic");
            float acc = ExtractFloat(inventoryItem, "accModifier", "AccModifier", "acc", "ACC", "accuracy", "Accuracy");
            float agi = ExtractFloat(inventoryItem, "agiModifier", "AgiModifier", "agi", "AGI", "agility", "Agility");

            // If all zero, try nested object (TotalStats / StatModifiers / SimplifiedStatModifiers)
            if (Mathf.Approximately(hp, 0) &&
                Mathf.Approximately(str, 0) &&
                Mathf.Approximately(mag, 0) &&
                Mathf.Approximately(acc, 0) &&
                Mathf.Approximately(agi, 0))
            {
                object nested =
                    ExtractObject(inventoryItem, "TotalStats", "totalStats", "StatModifiers", "statModifiers", "SimplifiedStatModifiers", "simplifiedStatModifiers");

                if (nested != null)
                {
                    hp = ExtractFloat(nested, "hp", "HP", "Hp");
                    str = ExtractFloat(nested, "str", "STR", "Str");
                    mag = ExtractFloat(nested, "mag", "MAG", "Mag");
                    acc = ExtractFloat(nested, "acc", "ACC", "Acc");
                    agi = ExtractFloat(nested, "agi", "AGI", "Agi");
                }
            }

            // Write to PotionItem (typical field names)
            SetPotionFloat(p, hp, "hpModifier", "HpModifier", "hp", "HP");
            SetPotionFloat(p, agi, "agiModifier", "AgiModifier", "agi", "AGI");
            SetPotionFloat(p, str, "strModifier", "StrModifier", "str", "STR");
            SetPotionFloat(p, mag, "magModifier", "MagModifier", "mag", "MAG");
            SetPotionFloat(p, acc, "accModifier", "AccModifier", "acc", "ACC");
        }

        // =====================================================================
        // INTERNAL: Reflection on PlayerInventory
        // =====================================================================

        /// <summary>
        /// Gets PlayerInventory singleton instance via reflection
        /// </summary>
        /// <returns>PlayerInventory instance or null</returns>
        private object GetPlayerInventoryInstance()
        {
            var t = FindTypeInAppDomain("PlayerInventory");
            if (t == null) return null;
            return GetStaticMemberValue(t, "Instance");
        }

        /// <summary>
        /// Extracts inventory items from PlayerInventory instance
        /// </summary>
        /// <param name="playerInventoryInstance">PlayerInventory instance</param>
        /// <returns>Enumerable of inventory items</returns>
        private IEnumerable<object> ExtractInventoryItems(object playerInventoryInstance)
        {
            if (playerInventoryInstance == null) return null;

            var t = playerInventoryInstance.GetType();

            // Try methods first
            foreach (var mName in new[] { "GetAllItemsSafe", "GetAllItems", "GetItems", "GetInventoryItems" })
            {
                var m = t.GetMethod(mName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (m == null) continue;

                try
                {
                    var res = m.Invoke(playerInventoryInstance, null);
                    if (res is IEnumerable enumerable)
                        return enumerable.Cast<object>();
                }
                catch { }
            }

            // Try properties/fields
            foreach (var name in new[] { "items", "_items", "inventoryItems", "InventoryItems", "Items", "allItems" })
            {
                var v = GetInstanceMemberValue(playerInventoryInstance, name);
                if (v is IEnumerable enumerable && !(v is string))
                    return enumerable.Cast<object>();
            }

            // Try all fields
            var fields = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            foreach (var f in fields)
            {
                if (f == null) continue;
                if (!typeof(IEnumerable).IsAssignableFrom(f.FieldType)) continue;

                try
                {
                    var v = f.GetValue(playerInventoryInstance);
                    if (v is IEnumerable enumerable && !(v is string))
                        return enumerable.Cast<object>();
                }
                catch { }
            }

            return null;
        }

        /// <summary>
        /// Extracts item ID from inventory item object
        /// </summary>
        /// <param name="inventoryItem">Inventory item object</param>
        /// <returns>Item ID or 0</returns>
        private int ExtractItemId(object inventoryItem)
        {
            if (inventoryItem == null) return 0;

            foreach (var c in new[] { "ItemID", "itemID", "ItemId", "itemId", "id", "ID" })
            {
                var v = GetInstanceMemberValue(inventoryItem, c);
                if (v == null) continue;

                if (v is int i) return i;
                if (int.TryParse(v.ToString(), out int parsed)) return parsed;
            }

            return 0;
        }

        /// <summary>
        /// Extracts stack count from inventory item object
        /// </summary>
        /// <param name="inventoryItem">Inventory item object</param>
        /// <returns>Stack count (minimum 1)</returns>
        private int ExtractStackCount(object inventoryItem)
        {
            if (inventoryItem == null) return 1;

            foreach (var c in new[] { "StackCount", "stackCount", "Quantity", "quantity", "Count", "count", "Amount", "amount" })
            {
                var v = GetInstanceMemberValue(inventoryItem, c);
                if (v == null) continue;

                if (v is int i) return i;
                if (float.TryParse(v.ToString(), out float f)) return Mathf.RoundToInt(f);
            }

            return 1;
        }

        /// <summary>
        /// Tries to consume item from actual PlayerInventory via reflection
        /// </summary>
        /// <param name="itemId">Item ID to consume</param>
        /// <param name="amount">Amount to consume</param>
        private void TryConsumeFromPlayerInventory(int itemId, int amount)
        {
            var inv = GetPlayerInventoryInstance();
            if (inv == null) return;

            var t = inv.GetType();

            string[] methodCandidates =
            {
                "RemoveItemById",
                "RemoveItem",
                "ConsumeItem",
                "UseItem",
                "DecreaseItem",
                "RemoveById"
            };

            foreach (var mName in methodCandidates)
            {
                try
                {
                    // 🔴 MODIFY HERE: Specify parameter types to avoid ambiguity
                    var m = t.GetMethod(mName,
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null,
                        new Type[] { typeof(int), typeof(int) },
                        null);

                    if (m == null) continue;

                    // Try with 2 parameters
                    m.Invoke(inv, new object[] { itemId, amount });
                    Log($"✅ PlayerInventory.{mName}({itemId},{amount}) called.");
                    return;
                }
                catch { }

                try
                {
                    // 🔴 ALSO TRY WITH 1 PARAMETER
                    var m = t.GetMethod(mName,
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null,
                        new Type[] { typeof(int) },
                        null);

                    if (m == null) continue;

                    // Try with 1 parameter
                    m.Invoke(inv, new object[] { itemId });
                    Log($"✅ PlayerInventory.{mName}({itemId}) called.");
                    return;
                }
                catch { }
            }

            LogWarning("⚠️ No compatible consumption method found on PlayerInventory. In-fight will update UI, but roaming inventory might not update.");
        }

        // =====================================================================
        // REFLECTION HELPERS
        // =====================================================================

        /// <summary>
        /// Finds type by name in current AppDomain
        /// </summary>
        /// <param name="typeName">Name of type to find</param>
        /// <returns>Type object or null</returns>
        private static Type FindTypeInAppDomain(string typeName)
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var a in assemblies)
            {
                try
                {
                    var t = a.GetTypes().FirstOrDefault(x => x.Name == typeName);
                    if (t != null) return t;
                }
                catch { }
            }
            return null;
        }

        /// <summary>
        /// Gets static member value via reflection
        /// </summary>
        /// <param name="t">Type containing the member</param>
        /// <param name="memberName">Name of member</param>
        /// <returns>Member value or null</returns>
        private static object GetStaticMemberValue(Type t, string memberName)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            var p = t.GetProperty(memberName, flags);
            if (p != null) return p.GetValue(null);

            var f = t.GetField(memberName, flags);
            if (f != null) return f.GetValue(null);

            return null;
        }

        /// <summary>
        /// Gets instance member value via reflection
        /// </summary>
        /// <param name="obj">Object instance</param>
        /// <param name="memberName">Name of member</param>
        /// <returns>Member value or null</returns>
        private static object GetInstanceMemberValue(object obj, string memberName)
        {
            if (obj == null) return null;
            var t = obj.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            var p = t.GetProperty(memberName, flags);
            if (p != null) return p.GetValue(obj);

            var f = t.GetField(memberName, flags);
            if (f != null) return f.GetValue(obj);

            return null;
        }

        /// <summary>
        /// Extracts object value by trying multiple possible member names
        /// </summary>
        /// <param name="obj">Source object</param>
        /// <param name="names">Possible member names</param>
        /// <returns>First found value or null</returns>
        private static object ExtractObject(object obj, params string[] names)
        {
            foreach (var n in names)
            {
                var v = GetInstanceMemberValue(obj, n);
                if (v != null) return v;
            }
            return null;
        }

        /// <summary>
        /// Extracts string value by trying multiple possible member names
        /// </summary>
        /// <param name="obj">Source object</param>
        /// <param name="names">Possible member names</param>
        /// <returns>First found string value or null</returns>
        private static string ExtractString(object obj, params string[] names)
        {
            foreach (var n in names)
            {
                var v = GetInstanceMemberValue(obj, n);
                if (v == null) continue;
                var s = v.ToString();
                if (!string.IsNullOrWhiteSpace(s)) return s;
            }
            return null;
        }

        /// <summary>
        /// Extracts float value by trying multiple possible member names
        /// </summary>
        /// <param name="obj">Source object</param>
        /// <param name="names">Possible member names</param>
        /// <returns>First found float value or 0</returns>
        private static float ExtractFloat(object obj, params string[] names)
        {
            foreach (var n in names)
            {
                var v = GetInstanceMemberValue(obj, n);
                if (v == null) continue;

                if (v is float f) return f;
                if (v is int i) return i;
                if (v is double d) return (float)d;

                if (float.TryParse(v.ToString(), out float parsed))
                    return parsed;
            }
            return 0f;
        }

        // =====================================================================
        // POTIONITEM ACCESS VIA REFLECTION (TO AVOID NAME DEPENDENCIES)
        // =====================================================================

        /// <summary>
        /// Gets item ID from PotionItem via reflection
        /// </summary>
        /// <param name="p">PotionItem instance</param>
        /// <returns>Item ID or 0</returns>
        private static int GetPotionItemId(PotionItem p)
        {
            if (p == null) return 0;
            object v = GetInstanceMemberValue(p, "itemID") ?? GetInstanceMemberValue(p, "ItemID") ?? GetInstanceMemberValue(p, "id") ?? GetInstanceMemberValue(p, "ID");
            if (v is int i) return i;
            if (v != null && int.TryParse(v.ToString(), out int parsed)) return parsed;
            return 0;
        }

        /// <summary>
        /// Gets item name from PotionItem via reflection
        /// </summary>
        /// <param name="p">PotionItem instance</param>
        /// <returns>Item name or empty string</returns>
        private static string GetPotionItemName(PotionItem p)
        {
            if (p == null) return "";
            object v = GetInstanceMemberValue(p, "itemName") ?? GetInstanceMemberValue(p, "ItemName") ?? GetInstanceMemberValue(p, "name") ?? GetInstanceMemberValue(p, "Name");
            return v != null ? v.ToString() : "";
        }

        /// <summary>
        /// Sets integer value on PotionItem via reflection
        /// </summary>
        /// <param name="p">Target PotionItem</param>
        /// <param name="value">Value to set</param>
        /// <param name="names">Possible member names</param>
        private static void SetPotionInt(PotionItem p, int value, params string[] names)
        {
            SetPotionValue(p, value, names);
        }

        /// <summary>
        /// Sets float value on PotionItem via reflection
        /// </summary>
        /// <param name="p">Target PotionItem</param>
        /// <param name="value">Value to set</param>
        /// <param name="names">Possible member names</param>
        private static void SetPotionFloat(PotionItem p, float value, params string[] names)
        {
            SetPotionValue(p, value, names);
        }

        /// <summary>
        /// Sets string value on PotionItem via reflection
        /// </summary>
        /// <param name="p">Target PotionItem</param>
        /// <param name="value">Value to set</param>
        /// <param name="names">Possible member names</param>
        private static void SetPotionString(PotionItem p, string value, params string[] names)
        {
            SetPotionValue(p, value, names);
        }

        /// <summary>
        /// Sets object value on PotionItem via reflection
        /// </summary>
        /// <param name="p">Target PotionItem</param>
        /// <param name="value">Value to set</param>
        /// <param name="names">Possible member names</param>
        private static void SetPotionObject(PotionItem p, object value, params string[] names)
        {
            SetPotionValue(p, value, names);
        }

        /// <summary>
        /// Sets value on PotionItem via reflection with type conversion
        /// </summary>
        /// <param name="p">Target PotionItem</param>
        /// <param name="value">Value to set</param>
        /// <param name="names">Possible member names</param>
        private static void SetPotionValue(PotionItem p, object value, params string[] names)
        {
            if (p == null) return;

            var t = p.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (var n in names)
            {
                var prop = t.GetProperty(n, flags);
                if (prop != null && prop.CanWrite)
                {
                    try
                    {
                        object casted = ChangeTypeIfNeeded(value, prop.PropertyType);
                        prop.SetValue(p, casted);
                        return;
                    }
                    catch { }
                }

                var field = t.GetField(n, flags);
                if (field != null)
                {
                    try
                    {
                        object casted = ChangeTypeIfNeeded(value, field.FieldType);
                        field.SetValue(p, casted);
                        return;
                    }
                    catch { }
                }
            }
        }

        /// <summary>
        /// Converts value to target type if needed
        /// </summary>
        /// <param name="value">Source value</param>
        /// <param name="targetType">Target type</param>
        /// <returns>Converted value</returns>
        private static object ChangeTypeIfNeeded(object value, Type targetType)
        {
            if (value == null) return null;

            if (targetType.IsInstanceOfType(value))
                return value;

            try
            {
                if (targetType == typeof(float))
                {
                    if (value is int i) return (float)i;
                    if (value is double d) return (float)d;
                    if (float.TryParse(value.ToString(), out float f)) return f;
                }

                if (targetType == typeof(int))
                {
                    if (value is float f) return Mathf.RoundToInt(f);
                    if (int.TryParse(value.ToString(), out int i)) return i;
                }

                if (targetType == typeof(string))
                    return value.ToString();

                // Fallback
                return Convert.ChangeType(value, targetType);
            }
            catch
            {
                return value;
            }
        }

        // =====================================================================
        // LOGGING UTILITIES
        // =====================================================================

        /// <summary>
        /// Logs message if verbose logs enabled
        /// </summary>
        /// <param name="msg">Message to log</param>
        private void Log(string msg) { if (verboseLogs) Debug.Log(msg); }

        /// <summary>
        /// Logs warning if verbose logs enabled
        /// </summary>
        /// <param name="msg">Warning message</param>
        private void LogWarning(string msg) { if (verboseLogs) Debug.LogWarning(msg); }

        /// <summary>
        /// Logs error message (always shown)
        /// </summary>
        /// <param name="msg">Error message</param>
        private void LogError(string msg) { Debug.LogError(msg); }
    }
}