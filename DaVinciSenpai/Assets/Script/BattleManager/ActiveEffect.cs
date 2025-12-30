// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/ActiveEffect.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using UnityEngine;

/// <summary>
/// Rappresenta un effetto temporaneo attivo che persiste attraverso i turni di combattimento.
/// Tiene traccia dell'effetto applicato, della sua durata residua e delle entità coinvolte.
/// </summary>
public class ActiveEffect
{
    /// <summary>
    /// Combattente che ha applicato l'effetto.
    /// </summary>
    public IFighter Source { get; }
    /// <summary>
    /// Combattente che è soggetto all'effetto.
    /// </summary>
    public IFighter Target { get; }

    /// <summary>
    /// Effetto che viene applicato al bersaglio.
    /// </summary>
    public Effect Effect { get; }

    /// <summary>
    /// Durata residua dell'effetto in turni.
    /// </summary>
    public int Duration { get; set; }

    /// <summary>
    /// Costruttore per creare un nuovo effetto attivo.
    /// </summary>
    /// <param name="source">Combattente che applica l'effetto</param>
    /// <param name="target">Combattente che riceve l'effetto</param>
    /// <param name="effect">Effetto da applicare</param>
    /// <param name="duration">Durata iniziale in turni</param>
    public ActiveEffect(IFighter source, IFighter target, Effect effect, int duration)
    {
        Source = source;
        Target = target;
        Effect = effect;
        Duration = duration;
    }
}