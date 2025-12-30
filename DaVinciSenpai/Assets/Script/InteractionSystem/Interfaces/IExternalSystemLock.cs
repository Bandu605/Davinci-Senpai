// -----------------------------------------------------------------------------------------
// File: Script/Interfaces/IExternalSystemLock.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
/// <summary>
/// External control interface for gameplay system locking during UI interactions and cinematics.
/// Enables coordinated control suspension across multiple systems for immersive experiences.
/// Used by inventory, dialogue, and menu systems to temporarily disable player control.
/// Maintains gameplay integrity during non-interactive sequences and UI interactions.
/// </summary>
public interface IExternalSystemLock
{
    /// <summary>
    /// Movement system control method for enabling/disabling player locomotion.
    /// Prevents player movement during inventory access, dialogues, and cutscenes.
    /// Should preserve gravity application while blocking directional input.
    /// </summary>
    /// <param name="locked">True to disable movement, false to enable</param>
    void SetExternalMovementLock(bool locked);

    /// <summary>
    /// Camera control method for cursor locking and camera rotation management.
    /// Switches between gameplay (locked cursor) and UI (free cursor) interaction modes.
    /// Essential for seamless transitions between gameplay and interface interactions.
    /// </summary>
    /// <param name="locked">True to lock cursor for gameplay, false for UI interaction</param>
    void LockCursor(bool locked);
}