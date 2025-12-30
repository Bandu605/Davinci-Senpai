// -----------------------------------------------------------------------------------------
// File: Script/Save/ISavable.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

/// <summary>
/// Interfaccia base per tutti gli oggetti che devono essere salvati e ripristinati.
/// Qualsiasi componente che implementa ISaveable può partecipare al sistema di salvataggio.
/// </summary>
public interface ISaveable
{
    /// <summary>
    /// Cattura lo stato corrente dell'oggetto.
    /// 
    /// Deve restituire un oggetto **completamente serializzabile**
    /// (es: classi semplici, struct, dizionari, liste, tipi primitivi).
    /// 
    /// Questo metodo viene chiamato dal SaveSystem durante il salvataggio.
    /// </summary>
    /// <returns>
    /// Oggetto contenente i dati da salvare (posizione, stato, flag, progressi, ecc.).
    /// </returns>
    object CaptureState();

    /// <summary>
    /// Ripristina lo stato precedentemente salvato.
    /// 
    /// Il parametro <paramref name="state"/> è lo stesso oggetto
    /// restituito da <see cref="CaptureState"/> durante il salvataggio.
    /// 
    /// Questo metodo viene chiamato dal SaveSystem durante il caricamento.
    /// </summary>
    /// <param name="state">
    /// Stato serializzato dell'oggetto da ripristinare.
    /// </param>
    void RestoreState(object state);

    /// <summary>
    /// Restituisce un identificatore univoco per questo oggetto.
    /// 
    /// Serve come chiave nel file di salvataggio per associare
    /// correttamente i dati salvati all'oggetto giusto.
    /// 
    /// ⚠️ Deve essere:
    /// - UNIVOCO nella scena (o nel mondo)
    /// - STABILE nel tempo (non deve cambiare tra sessioni)
    /// 
    /// Tipicamente è:
    /// - un GUID serializzato
    /// - o una combinazione di nome + ID persistente
    /// </summary>
    /// <returns>
    /// Stringa univoca usata come chiave nel sistema di salvataggio.
    /// </returns>
    string GetUniqueId();
}
