// -----------------------------------------------------------------------------------------
// File: Script/Abilities/TargetType.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

/// <summary>
/// Defines the valid target groups for abilities and effects in battle.
/// Determines which fighters can be selected or are affected by an action.
/// </summary>
public enum TargetType
{
    /// <summary>
    /// Ability can only target the caster themselves.
    /// </summary>
    Self,
    /// <summary>
    /// Ability can target any member of the caster's party (including the caster).
    /// </summary>
    Party,

    /// <summary>
    /// Ability can target any enemy fighter.
    /// </summary>
    Enemy
}