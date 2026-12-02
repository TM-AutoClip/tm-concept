using TMConcept.Core.Hardware;
using TMConcept.Core.Models;

namespace TMConcept.Core.AppOllama;

/// <summary>The contract of <see cref="AppModelAdvisor"/>: what a model of the app's own Ollama copy needs, whether it fits a card, and its catalog entry.</summary>
public interface IAppModelAdvisor
{
    /// <summary>The model of <paramref name="tag"/> among the offered ones (built in or added); null when the app does not offer it.</summary>
    AppModelInfo? Find(string tag);

    /// <summary>The facts of a tag the app does not offer: its size from the disk, a small context and a cautious KV figure, no vision.</summary>
    AppModelInfo Unknown(string tag, long bytes);

    /// <summary>Graphics memory <paramref name="model"/> needs with <paramref name="contextTokens"/> (null = its own context).</summary>
    long CardBytes(AppModelInfo model, long? contextTokens = null);

    /// <summary>The smallest card class that holds <paramref name="model"/> with its context.</summary>
    VramTier Tier(AppModelInfo model);

    /// <summary>Whether <paramref name="model"/> fits a card with <paramref name="cardBytes"/> of own memory (null or 0 = the processor).</summary>
    AppModelFit Fit(AppModelInfo model, long? cardBytes);

    /// <summary>The recommended models of a card class, best first.</summary>
    IReadOnlyList<AppModelInfo> For(VramTier tier);

    /// <summary>The catalog entry of <paramref name="model"/> (provider <see cref="ModelProviders.AppOllama"/>).</summary>
    CatalogModel Entry(AppModelInfo model);
}
