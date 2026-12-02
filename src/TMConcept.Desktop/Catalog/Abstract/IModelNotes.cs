using TMConcept.Core.AppOllama;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Catalog;

/// <summary>What <see cref="ModelNotes"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IModelNotes
{
    /// <summary>The notes of <paramref name="model"/>, one fact per line.</summary>
    IReadOnlyList<string> Lines(CatalogModel model, ModelFacts facts);

    /// <summary>The notes of <paramref name="model"/> as one text (a line per fact).</summary>
    string Text(CatalogModel model, ModelFacts facts);

    /// <summary>
    /// The notes of one of the app's own Ollama models on Settings → Local AI (its size, card fit and licence are on the row already): the
    /// context it is run with and was trained with, whether it reads images and whether it can think.
    /// </summary>
    string Text(AppModelInfo model);

    /// <summary>
    /// The tip over a list: which entries share useful facts — free without a key (local models; a server the user added has no recorded
    /// price, so it is not called free), speak <paramref name="language"/>, speak with your own voice samples, allow commercial use, run on
    /// this computer (<see cref="RunsHere"/>), and those that do all of these at once. Empty when no line has a name.
    /// </summary>
    string ListTip(IReadOnlyList<(CatalogModel Model, ModelFacts Facts)> entries, string language);
}
