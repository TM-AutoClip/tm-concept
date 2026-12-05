using TMConcept.Core.Models;

namespace TMConcept.Providers.Catalog;

/// <summary>
/// What the model lists of the user's keys (<see cref="IAccountModelList"/>, plan 0.1.96) mean for the catalog: the listed models a provider's
/// file does not describe, offered by the file's template, and which built-in models the key cannot call.
/// </summary>
public interface IAccountCatalogModels
{
    /// <summary>The catalog entries of the listed ids that no catalog file describes (only for a provider whose file has a template).</summary>
    IReadOnlyList<CatalogModel> Added(IReadOnlyDictionary<string, IReadOnlyList<string>> lists);

    /// <summary>
    /// Whether <paramref name="model"/> is offered: a provider whose key listed its models offers only those (a built-in model missing from
    /// the list cannot be called with that key); any other model is offered.
    /// </summary>
    bool Offered(CatalogModel model, IReadOnlyDictionary<string, IReadOnlyList<string>> lists);
}
