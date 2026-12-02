using TMConcept.Core.Components;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Hardware;
using TMConcept.Core.Models;

namespace TMConcept.Core.AppOllama;

/// <summary>
/// What a model of the app's own Ollama copy needs and whether it fits a card: graphics memory = its download (weights and vision part) + the
/// KV cache of its context (<see cref="AppModelInfo.KvBytesPerToken"/> × <see cref="AppModelInfo.ContextTokens"/>) +
/// <see cref="AppOllamaDefaults.OverheadBytes"/>; it fits when that is at most the card's own memory. Estimates: Ollama itself measures and
/// moves what does not fit to main memory (slower), it never refuses.
/// </summary>
/// <remarks>0.1.88: was a static class reading the static model set; now a service of the app's container over <see cref="IAppModelSet"/>.</remarks>
public sealed class AppModelAdvisor(IAppModelSet set) : IAppModelAdvisor
{
    private const double Gibibyte = 1024.0 * 1024 * 1024;

    /// <summary>The model of <paramref name="tag"/> in <see cref="AppModelSet"/> (built in or added); null when the app does not offer it.</summary>
    public AppModelInfo? Find(string tag) => set.Models.FirstOrDefault(m => string.Equals(m.Tag, tag, StringComparison.Ordinal));

    /// <summary>
    /// The facts of a tag the app does not offer (pulled by an older version or by hand into its folder): its size from the disk, a small
    /// context and a cautious KV figure, no vision.
    /// </summary>
    public AppModelInfo Unknown(string tag, long bytes) =>
        new(tag, tag, tag.Split(':')[0], bytes, 8_192, 8_192, 64 * 1024, false, false, string.Empty, LicenseUse.Commercial, string.Empty, string.Empty);

    /// <summary>Graphics memory <paramref name="model"/> needs with <paramref name="contextTokens"/> (null = its own context).</summary>
    public long CardBytes(AppModelInfo model, long? contextTokens = null)
    {
        ArgumentNullException.ThrowIfNull(model);
        var context = contextTokens is > 0 ? contextTokens.Value : model.ContextTokens;
        return model.Bytes + (model.KvBytesPerToken * context) + AppOllamaDefaults.OverheadBytes;
    }

    /// <summary>The smallest card class that holds <paramref name="model"/> with its context.</summary>
    public VramTier Tier(AppModelInfo model) => VramTiers.ForModel(Math.Ceiling(CardBytes(model) / Gibibyte * 10) / 10);

    /// <summary>
    /// Whether <paramref name="model"/> fits a card with <paramref name="cardBytes"/> of own memory (null or 0 = no usable card, or its
    /// memory unknown: the processor).
    /// </summary>
    public AppModelFit Fit(AppModelInfo model, long? cardBytes)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (cardBytes is not > 0)
        {
            return AppModelFit.Processor;
        }

        return CardBytes(model) <= cardBytes.Value ? AppModelFit.Fits : AppModelFit.TooLarge;
    }

    /// <summary>The recommended models of a card class, best first (<see cref="AppModelCatalog.Recommended"/>).</summary>
    public IReadOnlyList<AppModelInfo> For(VramTier tier) =>
        AppModelCatalog.Recommended.TryGetValue(tier, out var tags) ? tags.Select(Find).OfType<AppModelInfo>().ToList() : [];

    /// <summary>
    /// The catalog entry of a model: chat with a JSON schema (Ollama turns it into a grammar) and vision when it reads images; free; its
    /// context and an answer limit from that context (<see cref="EndpointCodes.DefaultMaxOutput"/>); it needs the app's Ollama and itself
    /// (the storage manager shows who uses them); its graphics card class and license (0.1.88: was the registry's static Entry).
    /// </summary>
    public CatalogModel Entry(AppModelInfo model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new CatalogModel
        {
            Provider = ModelProviders.AppOllama,
            Id = model.Tag,
            Name = model.Name + " · " + AppOllamaDefaults.Name,
            Capabilities = ModelCapability.Chat | ModelCapability.Schema | (model.Vision ? ModelCapability.Vision : 0),
            ContextTokens = model.ContextTokens,
            MaxOutputTokens = EndpointCodes.DefaultMaxOutput(model.ContextTokens),
            Requires = [ComponentCodes.AppOllama, ComponentCodes.AppOllamaModelPrefix + model.Tag],
            MinVideoMemoryGb = (int)Tier(model),
            MemoryGb = (int)Math.Ceiling(model.Bytes / (1024.0 * 1024 * 1024)),
            License = model.License,
            LicenseUse = model.LicenseUse,
            LicenseUrl = model.LicenseUrl,
        };
    }
}
