using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Speech.Music;

/// <summary>
/// The common part of a local family's music model (music 1, 2 Dec 2026): the catalog entry and its family model (<see cref="LocalMusicVariant"/>),
/// whose longest piece is the model's longest. The family's sealed class says the rest (its length kind, prompt languages, words, settings).
/// </summary>
public abstract class LocalMusicModelBase(CatalogModel catalog, LocalMusicVariant variant) : MusicModelBase(catalog)
{
    /// <summary>The family's model of the catalog entry (its files, its longest piece).</summary>
    protected LocalMusicVariant Variant { get; } = variant ?? throw new ArgumentNullException(nameof(variant));
}
