using System.Text.Json.Nodes;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.Endpoints;

/// <summary>The HTTP layer of the local servers' own APIs: a GET with a short wait, a POST, and the pause between unload checks.</summary>
public interface ILocalServerHttp : IDisposable
{
    /// <summary>The local servers' transport (long waits).</summary>
    EndpointTransport Transport { get; }

    /// <summary>The provider HTTP layer the chat calls use.</summary>
    ProviderHttp Http { get; }

    /// <summary>GETs <paramref name="address"/>: the status (0 when nothing answered) and the JSON body.</summary>
    Task<(int Status, JsonNode? Body)> GetAsync(Uri address, string token, CancellationToken cancellationToken, TimeSpan? wait = null);

    /// <summary>POSTs <paramref name="body"/> to <paramref name="address"/> and reads the JSON answer.</summary>
    Task<JsonNode?> PostAsync(Uri address, JsonObject body, string token, string serverName, bool quiet, CancellationToken cancellationToken);

    /// <summary>Waits between two checks of an unload.</summary>
    Task PollDelayAsync(CancellationToken cancellationToken);
}
