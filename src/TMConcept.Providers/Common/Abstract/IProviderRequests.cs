namespace TMConcept.Providers.Common;

/// <summary>
/// What a client of a provider needs to send it a request (plan 0.1.98): where requests go, how the key is attached and the call that names
/// the provider, the model, its request id headers and its error reader for the HTTP layer. Every provider has it through
/// <see cref="ProviderBase"/>; a client takes this contract instead of the provider class, so a provider can change without its clients.
/// </summary>
public interface IProviderRequests
{
    /// <summary>The provider's display name (log lines and error texts).</summary>
    string Name { get; }

    /// <summary>The fixed address requests go to.</summary>
    Uri Address { get; }

    /// <summary>Attaches the key to a request in the provider's own header.</summary>
    void Authorize(HttpRequestMessage request, string apiKey);

    /// <summary>A request of this provider for <paramref name="model"/> (empty: no model).</summary>
    ProviderCall Call(string model = "");
}
