using Microsoft.Extensions.Logging;
using TMConcept.Core.Providers;

namespace TMConcept.Providers.Common;

/// <summary>
/// Shared body of a provider: the fixed address, the key test (a free GET with the key in the provider's own header) and the HTTP layer.
/// A subclass gives its address, test path and how the key is attached.
/// </summary>
public abstract class ProviderBase(IProviderHttp http, ILogger logger) : IProvider, IProviderRequests
{
    private static readonly IProviderErrorReader StandardErrors = new StandardErrorReader();

    /// <inheritdoc />
    public abstract string Code { get; }

    /// <inheritdoc />
    public abstract string Name { get; }

    /// <inheritdoc />
    public abstract Uri Address { get; }

    /// <inheritdoc />
    public abstract Uri KeyPage { get; }

    /// <inheritdoc />
    public virtual bool CanTest => true;

    /// <summary>The HTTP layer.</summary>
    protected IProviderHttp Http { get; } = http;

    /// <summary>Logger of the provider.</summary>
    protected ILogger Logger { get; } = logger;

    /// <summary>
    /// The response headers that carry this provider's request id, the first present one wins (1 Dec 2026, plan G2): the common names unless
    /// a provider names its own.
    /// </summary>
    public virtual IReadOnlyList<string> RequestIdHeaders => ProviderHeaders.RequestIdDefaults;

    /// <summary>How this provider's error bodies are read (1 Dec 2026, plan G5): the common shapes unless a provider has its own.</summary>
    public virtual IProviderErrorReader Errors => StandardErrors;

    /// <summary>A request of this provider for <paramref name="model"/> (empty: no model, e.g. the key test), for <see cref="ProviderHttp"/>.</summary>
    public ProviderCall Call(string model = "") => new(Name, model, RequestIdHeaders, Errors) { RateCode = RateCode };

    /// <summary>The failure code of this provider's 429 answer (plan 0.1.96): the common <c>rate</c> unless its limit is fixed and worth saying.</summary>
    public virtual string RateCode => ProviderCall.DefaultRateCode;

    /// <summary>Relative path of the free test request.</summary>
    protected virtual string TestPath => "models";

    /// <summary>Attaches the key to a request (each provider has its own header).</summary>
    public abstract void Authorize(HttpRequestMessage request, string apiKey);

    /// <inheritdoc />
    public async Task<ConnectionTest> TestAsync(string apiKey, CancellationToken cancellationToken)
    {
        if (!CanTest)
        {
            return new ConnectionTest(true, "untested", string.Empty);
        }

        try
        {
            await Http.SendAsync(() =>
            {
                var request = new HttpRequestMessage(HttpMethod.Get, new Uri(Address, TestPath));
                Authorize(request, apiKey);
                return request;
            }, Call(), apiKey, cancellationToken).ConfigureAwait(false);
            Logger.LogInformation("{Provider}: key test succeeded", Name);
            return new ConnectionTest(true, "ok", string.Empty);
        }
        catch (ProviderException ex)
        {
            Logger.LogWarning("{Provider}: key test failed ({Code})", Name, ex.Code);
            return new ConnectionTest(false, ex.Code, ex.Message);
        }
    }
}
