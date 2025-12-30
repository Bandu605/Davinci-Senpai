// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/AbilityAction.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

/// <summary>
/// Rappresenta un'azione di abilità selezionata, prima della determinazione dei bersagli.
/// Contiene solo il riferimento al combattente sorgente e all'abilità scelta.
/// </summary>
public class AbilityAction
{
    /// <summary>
    /// Combattente che eseguirà l'abilità.
    /// </summary>
    public IFighter Source { get; }
    /// <summary>
    /// Abilità che verrà eseguita.
    /// </summary>
    public IAbility Ability { get; }

    /// <summary>
    /// Costruttore dell'azione di abilità.
    /// </summary>
    /// <param name="source">Combattente sorgente che esegue l'abilità</param>
    /// <param name="ability">Abilità da eseguire</param>
    public AbilityAction(IFighter source, IAbility ability)
    {
        Source = source;
        Ability = ability;
    }
}