// -----------------------------------------------------------------------------------------
// File: Script/Inventory/ItemCategorySystem.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Sistema statico per la classificazione e categorizzazione degli oggetti basato su ID numerico.
/// Implementa un sistema di codifica a 4 cifre (D1-D2-D3D4) per organizzare gerarchicamente gli oggetti.
/// </summary>
/// <remarks>
/// Struttura ID: [D1][D2][D3D4]
/// - D1 (1000): Categoria principale (Tipo oggetto)
/// - D2 (100): Sottocategoria (Specializzazione)
/// - D3D4 (1-99): Identificativo specifico dell'oggetto
/// 
/// Sistema modulare ed estensibile per la gestione di inventory complessi.
/// </remarks>
public static class ItemIDSystem
{
    // ===================================
    // CORE ID PARSING METHODS
    // ===================================

    /// <summary>
    /// Estrae la categoria principale (prima cifra) dall'ID oggetto
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto (4 cifre)</param>
    /// <returns>Categoria principale (1-6) o 0 per ID non validi</returns>
    /// <example>GetItemType(1234) → 1</example>
    public static int GetItemType(int itemID)
    {
        return itemID / 1000; // D1
    }

    /// <summary>
    /// Estrae la sottocategoria (seconda cifra) dall'ID oggetto
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto (4 cifre)</param>
    /// <returns>Sottocategoria (0-9) all'interno della categoria principale</returns>
    /// <example>GetSubtype(1234) → 2</example>
    public static int GetSubtype(int itemID)
    {
        return (itemID / 100) % 10; // D2
    }

    /// <summary>
    /// Estrae l'identificativo specifico (ultime due cifre) dall'ID oggetto
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto (4 cifre)</param>
    /// <returns>ID univoco dell'oggetto all'interno della sottocategoria (01-99)</returns>
    /// <example>GetSpecificID(1234) → 34</example>
    public static int GetSpecificID(int itemID)
    {
        return itemID % 100; // D3D4
    }

    // ===================================
    // CATEGORY MAPPING METHODS
    // ===================================

    /// <summary>
    /// Restituisce il nome della categoria principale basata sull'ID oggetto
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto</param>
    /// <returns>Nome della categoria in formato stringa</returns>
    /// <remarks>
    /// Mappatura categorie:
    /// 1 → Armor, 2 → Weapon, 3 → Shield, 4 → Consumable, 5 → Collectible, 6 → Other
    /// </remarks>
    public static string GetCategoryName(int itemID)
    {
        int type = GetItemType(itemID);
        return type switch
        {
            1 => "Armor",
            2 => "Weapon",
            3 => "Shield",
            4 => "Consumable",
            5 => "Collectible",
            6 => "Other",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Restituisce il nome della sottocategoria basata sulle prime due cifre dell'ID
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto</param>
    /// <returns>Nome della sottocategoria in formato stringa</returns>
    /// <remarks>
    /// Gestisce combinazioni tipo-sottotipo per classificazione granulare
    /// </remarks>
    public static string GetSubcategoryName(int itemID)
    {
        int type = GetItemType(itemID);
        int subtype = GetSubtype(itemID);

        return (type, subtype) switch
        {
            // Armor subtypes
            (1, 1) => "Magical Armor",
            (1, 2) => "Physical Armor",

            // Weapon subtypes
            (2, 1) => "Swords",
            (2, 2) => "Magical Weapon",
            (2, 3) => "Other Weapons",

            // Shield subtypes
            (3, 1) => "Physical Shield",

            // Consumable subtypes
            (4, 1) => "Food",
            (4, 2) => "Potions",
            (4, 3) => "Other Consumables",

            // Collectible subtypes
            (5, 1) => "Blueprints",
            (5, 2) => "Paintings",

            // Other subtypes
            (6, 1) => "Key",
            (6, 2) => "QuestObject",
            (6, 3) => "Tokens",

            _ => "Unknown"
        };
    }

    // ===================================
    // EQUIPMENT SYSTEM INTEGRATION
    // ===================================

    /// <summary>
    /// Determina lo slot di equipaggiamento appropriato per l'oggetto
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto</param>
    /// <returns>EquipmentSlot corrispondente alla categoria dell'oggetto</returns>
    /// <remarks>
    /// Solo gli oggetti di tipo Armor, Weapon e Shield hanno slot di equipaggiamento specifici
    /// </remarks>
    public static EquipmentSlot GetEquipmentSlot(int itemID)
    {
        int type = GetItemType(itemID);
        return type switch
        {
            1 => EquipmentSlot.Armor,
            2 => EquipmentSlot.Weapon,
            3 => EquipmentSlot.Shield,
            _ => EquipmentSlot.None
        };
    }

    // ===================================
    // VALIDATION & UTILITY METHODS
    // ===================================

    /// <summary>
    /// Verifica se un ID oggetto è strutturalmente valido (4 cifre)
    /// </summary>
    /// <param name="itemID">ID da validare</param>
    /// <returns>True se l'ID è compreso tra 1000 e 9999</returns>
    public static bool IsValidItemID(int itemID)
    {
        return itemID >= 1000 && itemID <= 9999;
    }

    /// <summary>
    /// Genera una descrizione completa dell'oggetto basata sul suo ID
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto</param>
    /// <returns>Stringa formattata con tutte le informazioni categoriche</returns>
    public static string GetFullItemDescription(int itemID)
    {
        if (!IsValidItemID(itemID))
            return $"Invalid Item ID: {itemID}";

        return $"ID: {itemID} | " +
               $"Category: {GetCategoryName(itemID)} | " +
               $"Subcategory: {GetSubcategoryName(itemID)} | " +
               $"Specific ID: {GetSpecificID(itemID):00}";
    }

    /// <summary>
    /// Verifica se un oggetto è equipaggiabile
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto</param>
    /// <returns>True se l'oggetto appartiene alle categorie equipaggiabili</returns>
    public static bool IsEquipableItem(int itemID)
    {
        int type = GetItemType(itemID);
        return type == 1 || type == 2 || type == 3;
    }

    /// <summary>
    /// Verifica se un oggetto è consumabile
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto</param>
    /// <returns>True se l'oggetto appartiene alla categoria consumabili</returns>
    public static bool IsConsumableItem(int itemID)
    {
        return GetItemType(itemID) == 4;
    }

    /// <summary>
    /// Verifica se un oggetto è da collezione
    /// </summary>
    /// <param name="itemID">ID numerico dell'oggetto</param>
    /// <returns>True se l'oggetto appartiene alla categoria collezionabili</returns>
    public static bool IsCollectibleItem(int itemID)
    {
        return GetItemType(itemID) == 5;
    }
}