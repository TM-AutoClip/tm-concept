using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.OpenAICompatible;

/// <summary>
/// OpenRouter (openrouter.ai): reports the cost of each call in the usage, which is used as the exact cost. No <c>cache_control</c> is sent
/// (OpenRouter caches Anthropic models only on that opt-in), so its catalog lists no cache prices for them and the estimate assumes no
/// cache reads. Plan 0.1.97: a request to a free model of the last free list carries OpenRouter's fallback array (<c>models</c>) with only
/// free models (<see cref="IFreeModelFallbacks"/>), so it never ends on a paid model; a paid model gets no array.
/// </summary>
public sealed class OpenRouterProvider(IProviderHttp http, IFreeModelFallbacks freeFallbacks, ILogger<OpenRouterProvider> logger)
    : OpenAICompatibleProviderBase(http, logger)
{
    /// <summary>The provider code.</summary>
    public const string ProviderCode = "openrouter";

    private static readonly IProviderErrorReader OwnErrors = new OpenRouterErrorReader();

    /// <inheritdoc />
    public override IProviderErrorReader Errors => OwnErrors;

    /// <inheritdoc />
    public override string Code => ProviderCode;

    /// <inheritdoc />
    public override string Name => "OpenRouter";

    /// <inheritdoc />
    public override Uri Address { get; } = new("https://openrouter.ai/api/v1/");

    /// <inheritdoc />
    public override Uri KeyPage { get; } = new("https://openrouter.ai/settings/keys");

    /// <inheritdoc />
    protected override string TestPath => "key";

    /// <inheritdoc />
    public override void SetEffort(JsonObject body, string effort)
    {
        ArgumentNullException.ThrowIfNull(body);
        body["reasoning"] = new JsonObject { ["effort"] = effort };
    }

    /// <inheritdoc />
    public override void Extend(JsonObject body)
    {
        ArgumentNullException.ThrowIfNull(body);
        body["usage"] = new JsonObject { ["include"] = true };
        var model = body["model"] is JsonValue value && value.TryGetValue<string>(out var id) ? id : string.Empty;
        if (freeFallbacks.After(model) is { Count: > 0 } fallbacks)
        {
            body["models"] = new JsonArray([JsonValue.Create(model), .. fallbacks.Select(f => (JsonNode?)JsonValue.Create(f))]);
        }
    }
}
