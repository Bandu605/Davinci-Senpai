// -----------------------------------------------------------------------------------------
// File: Script/DialogueSystem/Core/DialogueCondition.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Serializable data structure representing a condition for dialogue node evaluation.
/// Defines criteria that must be met for a dialogue node to be accessible to the player.
/// Supports multiple condition types with configurable comparison operations.
/// </summary>
[System.Serializable]
public class DialogueCondition
{
    /// <summary>
    /// Type of condition to evaluate (e.g., inventory, quest status, flags).
    /// Determines which evaluation logic to apply.
    /// </summary>
    public ConditionType conditionType;

    /// <summary>
    /// Primary identifier key for the condition (e.g., item ID, quest ID, stat name).
    /// Used to reference the specific game element being checked.
    /// </summary>
    public string conditionKey;

    /// <summary>
    /// Target value to compare against during condition evaluation.
    /// Format varies based on conditionType (string, numeric, boolean representation).
    /// </summary>
    public string conditionValue;

    /// <summary>
    /// Mathematical comparison operator used for numeric condition evaluations.
    /// Defaults to Equality comparison for most condition types.
    /// </summary>
    public ComparisonOperator comparisonOperator = ComparisonOperator.Equal;

    /// <summary>
    /// Evaluates the condition based on its type and current game state.
    /// Routes to appropriate evaluation method and returns boolean result.
    /// </summary>
    /// <returns>True if condition is satisfied, false otherwise.</returns>
    /// <remarks>
    /// The evaluation logic varies significantly based on conditionType.
    /// Returns true by default for unknown condition types to prevent blocking dialogue flow.
    /// </remarks>
    public bool Evaluate()
    {
        switch (conditionType)
        {
            case ConditionType.HasItem:
                return CheckHasItem();
            case ConditionType.QuestStatus:
                return CheckQuestStatus(conditionKey, conditionValue);
            case ConditionType.StatValue:
                return CheckStatValue(conditionKey, conditionValue, comparisonOperator);
            case ConditionType.Flag:
                return DialogueManager.Instance.GetFlag(conditionKey);
            case ConditionType.CharacterUnlocked:
                return CheckCharacterUnlocked();
            case ConditionType.TimeOfDay:
                return CheckTimeOfDay(conditionValue);
            case ConditionType.Custom:
                return DialogueManager.Instance?.EvaluateCustomCondition(conditionKey, conditionValue) ?? false;
            default:
                return true;
        }
    }

    /// <summary>
    /// Checks if the player possesses a specific item in their inventory.
    /// </summary>
    /// <returns>True if player has the specified item, false otherwise.</returns>
    /// <remarks>
    /// Currently logs debug information - requires integration with InventorySystem.
    /// conditionKey should contain the item ID to check.
    /// </remarks>
    private bool CheckHasItem()
    {
        // Implement inventory logic
        Debug.Log($"Checking for item: {conditionKey}");
        return false;
    }

    /// <summary>
    /// Verifies the current status of a quest against a target value.
    /// </summary>
    /// <param name="questID">Unique identifier of the quest to check.</param>
    /// <param name="status">Target status value to compare against.</param>
    /// <returns>True if quest status matches target value, false otherwise.</returns>
    /// <remarks>
    /// Currently logs debug information - requires integration with QuestSystem.
    /// Common status values: "active", "completed", "failed".
    /// </remarks>
    private bool CheckQuestStatus(string questID, string status)
    {
        Debug.Log($"Checking quest status: {questID} == {status}");
        // Implement quest logic
        return true;
    }

    /// <summary>
    /// Compares a player statistic value against a target using specified operator.
    /// </summary>
    /// <param name="statName">Name of the player statistic to evaluate.</param>
    /// <param name="value">Target value as string (will be parsed to float).</param>
    /// <param name="op">Comparison operator to apply.</param>
    /// <returns>True if comparison succeeds, false otherwise.</returns>
    /// <remarks>
    /// Supports all standard mathematical comparison operators.
    /// Uses approximate equality for floating-point comparisons.
    /// </remarks>
    private bool CheckStatValue(string statName, string value, ComparisonOperator op)
    {
        float currentValue = GetStatValue(statName);
        float targetValue = float.Parse(value);

        switch (op)
        {
            case ComparisonOperator.Equal:
                return Mathf.Approximately(currentValue, targetValue);
            case ComparisonOperator.NotEqual:
                return !Mathf.Approximately(currentValue, targetValue);
            case ComparisonOperator.GreaterThan:
                return currentValue > targetValue;
            case ComparisonOperator.LessThan:
                return currentValue < targetValue;
            case ComparisonOperator.GreaterOrEqual:
                return currentValue >= targetValue;
            case ComparisonOperator.LessOrEqual:
                return currentValue <= targetValue;
            default:
                return false;
        }
    }

    /// <summary>
    /// Checks if a specific character is unlocked in the party system.
    /// </summary>
    /// <returns>True if character is unlocked, false otherwise.</returns>
    /// <remarks>
    /// Currently logs debug information - requires integration with PartySystem.
    /// conditionKey should contain the character identifier.
    /// </remarks>
    private bool CheckCharacterUnlocked()
    {
        Debug.Log($"Checking character unlocked: {conditionKey}");
        // Implement character logic
        return false;
    }

    /// <summary>
    /// Evaluates time-of-day conditions against the game's internal clock.
    /// </summary>
    /// <param name="timeCondition">Time specification (e.g., "day", "night", "12:00").</param>
    /// <returns>True if current time matches condition, false otherwise.</returns>
    /// <remarks>
    /// Currently logs debug information - requires integration with TimeSystem.
    /// Supports both categorical (day/night) and specific time comparisons.
    /// </remarks>
    private bool CheckTimeOfDay(string timeCondition)
    {
        Debug.Log($"Checking time of day: {timeCondition}");
        return true;
    }

    /// <summary>
    /// Retrieves the current value of a player statistic by name.
    /// </summary>
    /// <param name="statName">Name of the statistic to retrieve.</param>
    /// <returns>Current value of the statistic as float.</returns>
    /// <remarks>
    /// Placeholder implementation - requires integration with StatSystem.
    /// Should query the appropriate character or player statistics manager.
    /// </remarks>
    private float GetStatValue(string statName)
    {
        // Implement statistics logic
        return 0f;
    }
}

/// <summary>
/// Enumeration defining all supported condition types for dialogue evaluation.
/// Determines which game system to query when checking dialogue accessibility.
/// </summary>
public enum ConditionType
{
    /// <summary>
    /// Checks player inventory for item possession.
    /// conditionKey = item ID, conditionValue = required quantity.
    /// </summary>
    HasItem,

    /// <summary>
    /// Verifies current status of a quest.
    /// conditionKey = quest ID, conditionValue = target status.
    /// </summary>
    QuestStatus,

    /// <summary>
    /// Compares character statistic values.
    /// conditionKey = stat name, conditionValue = target value.
    /// </summary>
    StatValue,

    /// <summary>
    /// Checks boolean flags stored in DialogueManager.
    /// conditionKey = flag name, conditionValue not used.
    /// </summary>
    Flag,

    /// <summary>
    /// Verifies if a character is unlocked/available.
    /// conditionKey = character ID.
    /// </summary>
    CharacterUnlocked,

    /// <summary>
    /// Evaluates time-of-day conditions.
    /// conditionValue = time specification (e.g., "day", "night").
    /// </summary>
    TimeOfDay,

    /// <summary>
    /// Custom condition evaluated through DialogueManager callbacks.
    /// conditionKey = custom condition identifier.
    /// </summary>
    Custom
}

/// <summary>
/// Enumeration defining mathematical comparison operators for condition evaluation.
/// Used primarily with StatValue conditions for numeric comparisons.
/// </summary>
public enum ComparisonOperator
{
    /// <summary>
    /// Equality comparison (==)
    /// </summary>
    Equal,

    /// <summary>
    /// Inequality comparison (!=)
    /// </summary>
    NotEqual,

    /// <summary>
    /// Greater than comparison (>)
    /// </summary>
    GreaterThan,

    /// <summary>
    /// Less than comparison (<)
    /// </summary>
    LessThan,

    /// <summary>
    /// Greater than or equal comparison (>=)
    /// </summary>
    GreaterOrEqual,

    /// <summary>
    /// Less than or equal comparison (<=)
    /// </summary>
    LessOrEqual
}