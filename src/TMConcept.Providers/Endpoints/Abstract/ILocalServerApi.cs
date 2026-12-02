using TMConcept.Core.Endpoints;

namespace TMConcept.Providers.Endpoints;

/// <summary>The own API of a local server kind that lists, reports and unloads its models (Ollama, LM Studio).</summary>
public interface ILocalServerApi
{
    /// <summary>The server's text models.</summary>
    Task<List<ListedModel>> ListAsync(Uri root, string token, CancellationToken cancellationToken);

    /// <summary>The models the server has in memory now.</summary>
    Task<List<LoadedServerModel>> LoadedAsync(Uri root, string token, CancellationToken cancellationToken);

    /// <summary>Unloads a model; false when the server did not confirm it.</summary>
    Task<bool> UnloadAsync(Uri root, string token, string modelId, string serverName, CancellationToken cancellationToken);
}
