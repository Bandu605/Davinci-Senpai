// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Core/Enums.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

public enum QuestType
{
    Main,        // Storia principale
    Side,        // Secondaria
    Tutorial,    // Tutorial
    Collection,  // Raccolta oggetti
    Exploration  // Esplorazione
}

public enum QuestStatus
{
    NotStarted,
    Active,
    Completed,
    Failed
}

public enum ObjectiveType
{
    Simple,           // Si/No (parla con NPC)
    CollectItems,     // Raccogli X items
    KillEnemies,      // Uccidi X nemici
    ReachLocation,    // Raggiungi luogo
    InteractWithObjects, // Interagisci con X oggetti
    Custom            // Personalizzato
}