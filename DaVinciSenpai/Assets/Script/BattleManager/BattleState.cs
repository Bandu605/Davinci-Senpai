// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleState.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using BattleSystem;

/// <summary>
/// Abstract base class representing a single state in the battle finite state machine (FSM).
/// Each concrete state defines specific behavior for a phase of the battle (e.g., player turn, enemy turn, victory).
/// </summary>
public abstract class BattleState
{
    /// <summary>
    /// Called when the Battle State Machine enters this state.
    /// Use for initialization logic, UI setup, or triggering state-specific events.
    /// </summary>
    /// <param name="battleManager">Reference to the central BattleManager for accessing battle data and systems.</param>
    public abstract void OnEnter(BattleManager battleManager);
    /// <summary>
    /// Called every frame while this state is active.
    /// Use for per-frame logic like input checks, animations, or countdowns.
    /// </summary>
    /// <param name="battleManager">Reference to the central BattleManager for accessing battle data and systems.</param>
    public abstract void OnUpdate(BattleManager battleManager);

    /// <summary>
    /// Called when the Battle State Machine exits this state.
    /// Use for cleanup logic, resetting UI elements, or stopping state-specific processes.
    /// </summary>
    /// <param name="battleManager">Reference to the central BattleManager for accessing battle data and systems.</param>
    public abstract void OnExit(BattleManager battleManager);
}