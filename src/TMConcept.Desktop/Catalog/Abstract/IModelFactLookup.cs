using TMConcept.Core.Models;
using TMConcept.Core.Speech;

namespace TMConcept.Desktop.Catalog;

/// <summary>The contract of <see cref="ModelFactLookup"/>: the facts of a catalog model from the code's own catalogs.</summary>
public interface IModelFactLookup
{
    /// <summary>
    /// The facts of <paramref name="model"/>; <paramref name="engine"/> is its voice engine (null for other models), <paramref name="cardBytes"/>
    /// the memory of the card it would run on (null = unknown or none), <paramref name="noCard"/> whether there is no card it can use,
    /// <paramref name="processorChosen"/> whether the processor is chosen under Image acceleration and <paramref name="providerName"/> the
    /// display name of its provider (null = its code). The local image models are the app's catalog (with those the repository's catalog added).
    /// </summary>
    ModelFacts For(CatalogModel model, ISpeechEngine? engine, long? cardBytes, bool noCard, bool processorChosen = false, string? providerName = null);
}
