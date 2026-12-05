using TMConcept.Core.AppOllama;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;

namespace TMConcept.Providers.Catalog;

/// <summary>
/// The app's <see cref="IModelCatalog"/>: the embedded catalogs (<see cref="EmbeddedModelCatalog"/>, with their price updates) plus the
/// models of the user's local servers (<see cref="EndpointRegistry"/>: free, chat, no key). The endpoint part is rebuilt in one step whenever
/// the saved servers change, so a picker that loads after a change offers the new models, and a step choice of a deleted server's model is
/// not found (shown as no longer offered). The models of the app's own Ollama copy (<see cref="AppModelRegistry.Offered"/>, provider
/// <see cref="ModelProviders.AppOllama"/>: the installed ones and the catalogue's others, installed when a run starts) are added the same
/// way and follow their registry's changes. Prices and built-in prices concern
/// only the embedded models. Plan 0.1.96: the model lists of the user's keys (<see cref="IAccountModelList"/>, NVIDIA's) add the listed models
/// no file describes and hide a built-in model of that provider the key did not list (<see cref="IAccountCatalogModels"/>). A hidden one is
/// left out of <see cref="All"/> and <see cref="With"/> but still found by <see cref="Find"/>: a saved choice of it is shown as unavailable
/// with its own reason ("the key's model list does not include it") and its name, and the resolver still runs it on purpose (the list may
/// be older than the account; a refusal marks it no_access).
/// </summary>
public sealed class MergedModelCatalog : IModelCatalog
{
    private readonly IEmbeddedModelCatalog _embedded;
    private readonly IEndpointRegistry _endpoints;
    private readonly IAppModelRegistry _appModels;
    private readonly IAccountModelList _accountLists;
    private readonly IAccountCatalogModels _accountModels;
    private volatile IReadOnlyList<CatalogModel> _local = [];
    // The account lists as last read and the models they add, replaced in one step (a pair, so a reader never sees one without the other).
    private volatile Tuple<IReadOnlyDictionary<string, IReadOnlyList<string>>, IReadOnlyList<CatalogModel>> _account =
        Tuple.Create<IReadOnlyDictionary<string, IReadOnlyList<string>>, IReadOnlyList<CatalogModel>>(
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal), []);

    /// <summary>
    /// Merges <paramref name="embedded"/> with the models of <paramref name="endpoints"/>, of <paramref name="appModels"/> and of the
    /// account model lists (<paramref name="accountLists"/>, read through <paramref name="accountModels"/>) and follows their changes.
    /// </summary>
    public MergedModelCatalog(IEmbeddedModelCatalog embedded, IEndpointRegistry endpoints, IAppModelRegistry appModels, IAccountModelList accountLists,
        IAccountCatalogModels accountModels)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(appModels);
        ArgumentNullException.ThrowIfNull(accountLists);
        _embedded = embedded;
        _endpoints = endpoints;
        _appModels = appModels;
        _accountLists = accountLists;
        _accountModels = accountModels;
        Rebuild();
        RebuildAccount();
        endpoints.Changed += (_, _) => Rebuild();
        appModels.Changed += (_, _) => Rebuild();
        accountLists.Changed += (_, _) => RebuildAccount();
    }

    /// <inheritdoc />
    public IReadOnlyList<CatalogModel> All => [.. Online(_embedded.All), .. _account.Item2, .. _local];

    /// <inheritdoc />
    public IReadOnlyList<PriceTable> Prices => _embedded.Prices;

    /// <inheritdoc />
    public CatalogModel? Find(string provider, string id) =>
        new ProviderCode(provider).Origin is ModelOrigin.Endpoint or ModelOrigin.AppOllama
            ? _local.FirstOrDefault(m => m.Provider == provider && m.Id == id)
            : _embedded.Find(provider, id) ?? _account.Item2.FirstOrDefault(m => m.Provider == provider && m.Id == id);

    /// <inheritdoc />
    public CatalogModel? BuiltIn(string provider, string id) => _embedded.BuiltIn(provider, id);

    /// <inheritdoc />
    public IReadOnlyList<CatalogModel> With(ModelCapability capability) =>
        [.. Online(_embedded.With(capability)), .. _account.Item2.Where(m => (m.Capabilities & capability) == capability),
            .. _local.Where(m => (m.Capabilities & capability) == capability)];

    /// <inheritdoc />
    public void ApplyPrices(IReadOnlyList<PriceTable> tables) => _embedded.ApplyPrices(tables);

    private void Rebuild() => _local = [.. _appModels.Offered, .. _endpoints.All.SelectMany(EndpointCodes.Catalog)];

    private void RebuildAccount()
    {
        var lists = _accountLists.Lists;
        _account = Tuple.Create(lists, _accountModels.Added(lists));
    }

    /// <summary>The embedded models the account lists leave offered.</summary>
    private IEnumerable<CatalogModel> Online(IEnumerable<CatalogModel> models)
    {
        var part = _account;
        return models.Where(m => _accountModels.Offered(m, part.Item1));
    }
}
