using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Models;
using TMConcept.Providers.Chat;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.Google;

/// <summary>
/// Google's Gemini API: generativelanguage.googleapis.com, the key in <c>x-goog-api-key</c> (never in the address); the free key test lists
/// the models (<c>GET v1beta/models</c>). Speech (0.1.35), Lyria music (0.1.46) and, since plan 0.1.98, chat (<see cref="GeminiChatClient"/>,
/// Gemini's own <c>generateContent</c> format). A 429 has its own text (<see cref="RateCode"/>): the free tier's limits are small and are
/// only shown in AI Studio.
/// </summary>
public sealed class GoogleProvider(IProviderHttp http, ILogger<GoogleProvider> logger) : ProviderBase(http, logger), IChatTransport
{
    /// <summary>The provider code.</summary>
    public const string ProviderCode = "google";

    private static readonly IProviderErrorReader OwnErrors = new GeminiErrorReader();

    /// <inheritdoc />
    public override IProviderErrorReader Errors => OwnErrors;

    /// <inheritdoc />
    public override string Code => ProviderCode;

    /// <inheritdoc />
    public override string Name => "Google (Gemini API)";

    /// <inheritdoc />
    public override Uri Address { get; } = new("https://generativelanguage.googleapis.com/v1beta/");

    /// <inheritdoc />
    public override Uri KeyPage { get; } = new("https://aistudio.google.com/apikey");

    /// <inheritdoc />
    public override string RateCode => "rate.google";

    /// <inheritdoc />
    public override void Authorize(HttpRequestMessage request, string apiKey)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);
    }

    /// <inheritdoc />
    public IChatClient CreateChat(CatalogModel model, string apiKey) => new GeminiChatClient(this, Http, model, apiKey, Logger);
}
