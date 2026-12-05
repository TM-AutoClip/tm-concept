using System.Text.Json;
using TMConcept.Core.Models;

namespace TMConcept.Providers.Catalog;

/// <summary>
/// <see cref="IModelCatalog"/> from the embedded files <c>Catalogs/&lt;provider&gt;.json</c> (one per provider; a new provider = a new file;
/// <c>local.json</c> holds the models that run on this computer). Their prices are the built-in table; newer price tables (the repository's
/// prices file, OpenRouter's list) replace prices of known models. Local models are never repriced. Thread-safe reads; a new set of
/// prices replaces the list in one step. The repository's model catalog (0.1.26) may add models of the known providers and local image
/// models at start (<see cref="AddModels"/>); a built-in model is never replaced.
/// </summary>
public sealed class EmbeddedModelCatalog : IEmbeddedModelCatalog
{
    private const string Prefix = "TMConcept.Catalogs.";
    private readonly Lock _gate = new();
    private readonly IReadOnlyList<CatalogModel> _files;
    private readonly Dictionary<string, AccountModelTemplate> _templates = new(StringComparer.Ordinal);
    private volatile IReadOnlyList<CatalogModel> _embedded;
    private readonly PriceTable _builtIn;
    private volatile IReadOnlyList<CatalogModel> _all;
    private volatile IReadOnlyList<PriceTable> _prices;

    /// <summary>Reads the embedded catalogs.</summary>
    public EmbeddedModelCatalog()
    {
        var assembly = typeof(EmbeddedModelCatalog).Assembly;
        var models = new List<CatalogModel>();
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(Prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            var file = JsonSerializer.Deserialize(stream, ProvidersJsonContext.Default.ModelCatalogFile)
                ?? throw new InvalidDataException("Empty catalog file " + name);
            foreach (var model in file.Models)
            {
                model.Provider = file.Provider;
                model.PricedOn = model.PricedOn.Length > 0 ? model.PricedOn : file.PricedOn;
                model.PriceSource = PriceSources.BuiltIn;
                models.Add(model);
            }

            if (file.AccountModels is { } template)
            {
                // Plan 0.1.96: an unknown model has no known price, so only a free provider may offer one (a file that says otherwise is a
                // build error, caught by the catalog tests).
                if (!template.FreeTier)
                {
                    throw new InvalidDataException("The accountModels of " + name + " must be freeTier: an unlisted model has no price");
                }

                _templates[file.Provider] = template;
            }
        }

        _files = models;
        _embedded = models;
        _all = models;
        _builtIn = new PriceTable
        {
            Source = PriceSources.BuiltIn,
            PricedOn = models.Where(m => !m.RunsHere).Select(m => m.PricedOn).DefaultIfEmpty(string.Empty).Max()!,
        };
        _prices = [_builtIn];
    }

    /// <inheritdoc />
    public IReadOnlyList<CatalogModel> All => _all;

    /// <summary>The models of the embedded files only (what the app has built in; never the added ones).</summary>
    public IReadOnlyList<CatalogModel> FileModels => _files;

    /// <summary>
    /// Adds the models whose provider and id are new (the repository's model catalog, at start); returns how many were added. The prices
    /// applied so far are applied to them too.
    /// </summary>
    public int AddModels(IReadOnlyList<CatalogModel> models)
    {
        ArgumentNullException.ThrowIfNull(models);
        lock (_gate)
        {
            var added = models.Where(m => !_embedded.Any(e => e.Provider == m.Provider && e.Id == m.Id)).DistinctBy(m => (m.Provider, m.Id)).ToList();
            if (added.Count == 0)
            {
                return 0;
            }

            foreach (var model in added)
            {
                model.PricedOn = model.PricedOn.Length > 0 ? model.PricedOn : _builtIn.PricedOn;
                model.PriceSource = PriceSources.BuiltIn;
            }

            _embedded = [.. _embedded, .. added];
            ApplyPrices([.. _prices.Where(p => !ReferenceEquals(p, _builtIn))]);
            return added.Count;
        }
    }

    /// <inheritdoc />
    public IAccountModelTemplate? AccountTemplate(string provider) => _templates.GetValueOrDefault(provider);

    /// <inheritdoc />
    public IReadOnlyList<PriceTable> Prices => _prices;

    /// <inheritdoc />
    public CatalogModel? Find(string provider, string id) => _all.FirstOrDefault(m => m.Provider == provider && m.Id == id);

    /// <inheritdoc />
    public CatalogModel? BuiltIn(string provider, string id) => _embedded.FirstOrDefault(m => m.Provider == provider && m.Id == id);

    /// <inheritdoc />
    public IReadOnlyList<CatalogModel> With(ModelCapability capability) => _all.Where(m => (m.Capabilities & capability) == capability).ToList();

    /// <inheritdoc />
    public void ApplyPrices(IReadOnlyList<PriceTable> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var list = _embedded.Select(Copy).ToList();
        foreach (var table in tables)
        {
            foreach (var price in table.Models)
            {
                if (list.FirstOrDefault(m => m.Provider == price.Provider && m.Id == price.Id) is not { } model || model.RunsHere)
                {
                    continue;
                }

                model.InputUsd = price.InputUsd ?? model.InputUsd;
                model.OutputUsd = price.OutputUsd ?? model.OutputUsd;
                model.CacheReadUsd = price.CacheReadUsd ?? model.CacheReadUsd;
                model.CacheWriteUsd = price.CacheWriteUsd ?? model.CacheWriteUsd;
                model.LongInputUsd = price.LongInputUsd ?? model.LongInputUsd;
                model.LongOutputUsd = price.LongOutputUsd ?? model.LongOutputUsd;
                model.ImageUsd = price.ImageUsd ?? model.ImageUsd;
                model.SpeechUsdPerMillionCharacters = price.SpeechUsdPerMillionCharacters ?? model.SpeechUsdPerMillionCharacters;
                model.MusicUsdPerPiece = price.MusicUsdPerPiece ?? model.MusicUsdPerPiece;
                model.MusicUsdPerMinute = price.MusicUsdPerMinute ?? model.MusicUsdPerMinute;
                model.PricedOn = table.PricedOn;
                model.PriceSource = table.Source;
            }
        }

        _all = list;
        _prices = [_builtIn, .. tables];
    }

    private static CatalogModel Copy(CatalogModel m) => new()
    {
        Provider = m.Provider,
        Id = m.Id,
        Name = m.Name,
        Capabilities = m.Capabilities,
        InputUsd = m.InputUsd,
        OutputUsd = m.OutputUsd,
        CacheReadUsd = m.CacheReadUsd,
        CacheWriteUsd = m.CacheWriteUsd,
        LongContextTokens = m.LongContextTokens,
        LongInputUsd = m.LongInputUsd,
        LongOutputUsd = m.LongOutputUsd,
        ImageUsd = m.ImageUsd,
        SpeechUsdPerMillionCharacters = m.SpeechUsdPerMillionCharacters,
        MusicUsdPerPiece = m.MusicUsdPerPiece,
        MusicUsdPerMinute = m.MusicUsdPerMinute,
        MusicSeconds = m.MusicSeconds,
        MusicLyrics = m.MusicLyrics,
        ContextTokens = m.ContextTokens,
        MaxOutputTokens = m.MaxOutputTokens,
        Efforts = [.. m.Efforts],
        PricedOn = m.PricedOn,
        RetiresOn = m.RetiresOn,
        Terms = m.Terms,
        FreeTier = m.FreeTier,
        PriceSource = m.PriceSource,
        Requires = [.. m.Requires],
        MinVideoMemoryGb = m.MinVideoMemoryGb,
        MemoryGb = m.MemoryGb,
        License = m.License,
        LicenseUse = m.LicenseUse,
        LicenseUrl = m.LicenseUrl,
    };
}
