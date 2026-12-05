using TMConcept.Core.Models;

namespace TMConcept.Providers.Catalog;

/// <summary>
/// <see cref="IAccountCatalogModels"/> over the built-in catalog: a listed id the provider's file describes keeps the file's facts (context,
/// output limit, pictures, terms); any other id gets the file's template (<see cref="IAccountModelTemplate"/>: a free chat model with the
/// provider's terms; ids with a part of the template's skip list are not chat models and are left out). A provider without a template offers
/// no unknown model. A template marked <c>addOnly</c> (plan 0.1.97, OpenRouter's free list) only adds: its built-in models stay offered. No
/// provider is named here: everything comes from its file.
/// </summary>
public sealed class AccountCatalogModels(IEmbeddedModelCatalog embedded) : IAccountCatalogModels
{
    /// <inheritdoc />
    public IReadOnlyList<CatalogModel> Added(IReadOnlyDictionary<string, IReadOnlyList<string>> lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        var added = new List<CatalogModel>();
        foreach (var (provider, ids) in lists.OrderBy(l => l.Key, StringComparer.Ordinal))
        {
            if (embedded.AccountTemplate(provider) is not { } template)
            {
                continue;
            }

            added.AddRange(ids
                .Where(id => embedded.BuiltIn(provider, id) is null && !template.Skip.Any(part => id.Contains(part, StringComparison.OrdinalIgnoreCase)))
                .Order(StringComparer.Ordinal)
                .Select(id => new CatalogModel
                {
                    Provider = provider,
                    Id = id,
                    Name = id + template.NameSuffix,
                    Capabilities = template.Capabilities,
                    Terms = template.Terms,
                    FreeTier = template.FreeTier,
                    PriceSource = PriceSources.BuiltIn,
                }));
        }

        return added;
    }

    /// <inheritdoc />
    public bool Offered(CatalogModel model, IReadOnlyDictionary<string, IReadOnlyList<string>> lists)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(lists);
        return !lists.TryGetValue(model.Provider, out var ids) || ids.Count == 0 || embedded.AccountTemplate(model.Provider) is { AddOnly: true }
            || ids.Contains(model.Id, StringComparer.Ordinal);
    }
}
