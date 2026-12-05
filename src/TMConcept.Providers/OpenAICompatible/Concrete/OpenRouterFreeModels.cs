using System.Text.Json.Nodes;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.OpenAICompatible;

/// <summary>
/// OpenRouter's free models (plan 0.1.97): <c>GET /api/v1/models</c> read with the user's key when a key is saved (or connected) and on
/// "Refresh models"; only the ids that end in <see cref="FreeSuffix"/> and answer with text alone (<c>architecture.output_modalities</c>; a
/// picture or sound model of the list is left out) are kept. The catalog offers them as free-tier chat models from the template of
/// <c>Catalogs/openrouter.json</c>, whose <c>addOnly</c> keeps every built-in OpenRouter model offered (the list is the free models, not what
/// the key can reach). Its own class, not the provider's: the provider's free fallbacks read this list, so the list cannot depend on it. The
/// list itself is read by the shared <see cref="IModelListReader"/> (the same reading as NVIDIA's); only the two filters are this class's.
/// </summary>
public sealed class OpenRouterFreeModels(IModelListReader lists) : IAccountModelSource
{
    /// <summary>The ending of a free model's id.</summary>
    public const string FreeSuffix = ":free";

    /// <summary>OpenRouter's models list.</summary>
    public static readonly Uri ModelsAddress = new("https://openrouter.ai/api/v1/models");

    private static readonly IProviderErrorReader Errors = new OpenRouterErrorReader();

    /// <inheritdoc />
    public string Provider => OpenRouterProvider.ProviderCode;

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> FetchAsync(ApiKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        var ids = await lists.ReadIdsAsync(ModelsAddress, key.Secret, new ProviderCall("OpenRouter", string.Empty, ProviderHeaders.RequestIdDefaults, Errors),
            TextOnly, cancellationToken).ConfigureAwait(false);
        return [.. ids.Where(id => id.EndsWith(FreeSuffix, StringComparison.Ordinal))];
    }

    /// <summary>Whether a model answers with text alone (a model without the field is taken: older entries of the list lack it).</summary>
    private static bool TextOnly(JsonObject item) =>
        item["architecture"]?["output_modalities"] is not JsonArray outputs
        || (outputs.Count > 0 && outputs.All(o => o is JsonValue v && v.TryGetValue<string>(out var t) && t == "text"));
}
