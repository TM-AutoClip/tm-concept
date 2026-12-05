using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Music;

/// <summary>
/// The music models a page offers (S3, 28 Nov 2026, B8 of the code layout report: the music page and the video page's music choice each built
/// their own list with its own red / yellow / orange arithmetic): the catalog's music models with their label, install state and fit on this
/// computer (<see cref="Catalog.IModelOptionFactory"/>), in the one order of every model list (<see cref="IModelListOrder"/>: what runs here,
/// online, red last). The card is looked at once, off the window's thread.
/// </summary>
public interface IMusicModelList
{
    /// <summary>The models: <paramref name="local"/> null = all, true = the local ones, false = the online ones.</summary>
    Task<IReadOnlyList<MusicModelOption>> LoadAsync(bool? local);

    /// <summary>
    /// The option of <paramref name="key"/>; null when nothing was chosen or the chosen model is no longer listed: there is no default model,
    /// the user chooses (K12, 28 Nov 2026).
    /// </summary>
    MusicModelOption? Pick(IReadOnlyList<MusicModelOption> options, string? key);

    /// <summary>
    /// "Removed: its provider retired this model, choose a new model" when <paramref name="key"/> names a music model its provider retired
    /// (plan 0.1.95: such a model is not listed, so <see cref="Pick"/> leaves the choice empty); empty otherwise.
    /// </summary>
    string Removed(string? key);

    /// <summary>The yellow note of <paramref name="model"/> on this computer (empty before the first load, for a model without a note, for none).</summary>
    string CardWarning(CatalogModel? model);
}
