// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/SimplePickable.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Concrete implementation of BasePickable providing straightforward pickup functionality.
/// Serves as a ready-to-use component for basic pickable items without requiring custom logic.
/// Can be extended through inheritance for specialized pickup behaviors while maintaining
/// all the foundational functionality from BasePickable.
/// </summary>
public class SimplePickable : BasePickable
{
    // Inherits complete functionality from BasePickable
    // Override methods here for custom pickup behaviors

    /// <summary>
    /// Optional: Override for custom success behavior
    /// </summary>
    protected override System.Collections.IEnumerator HandlePickupSuccess()
    {
        Debug.Log($"✅ SimplePickable success per: {ItemName}");

        // Esegui il comportamento base
        yield return base.HandlePickupSuccess();

        // Aggiungi qui comportamenti aggiuntivi se necessario
    }

    /// <summary>
    /// Optional: Override for custom failure behavior
    /// </summary>
    protected override void OnPickupFailed()
    {
        Debug.LogWarning($"⚠️ SimplePickable fallito per: {ItemName}");
        base.OnPickupFailed();
    }
}
