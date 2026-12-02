using TMConcept.Core.Chat;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;

namespace TMConcept.Providers.Endpoints;

/// <summary>Ollama: native <c>/api/chat</c> (<see cref="OllamaChatClient"/>), memory from <c>/api/ps</c>; its OpenAI-compatible API under <c>/v1</c>.</summary>
public sealed class OllamaServerKind : LocalServerKindBase
{
    /// <inheritdoc />
    public override EndpointKind Kind => EndpointKind.Ollama;

    /// <inheritdoc />
    public override IChatClient CreateChat(ILocalServerSet servers, LocalEndpoint endpoint, EndpointModel? saved, CatalogModel model, string token)
    {
        ArgumentNullException.ThrowIfNull(servers);
        return new OllamaChatClient(endpoint, saved, model, token, servers.Ollama, servers.Servers, servers.Logger);
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<LoadedServerModel>> LoadedAsync(ILocalServerSet servers, LocalEndpoint endpoint,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(servers);
        ArgumentNullException.ThrowIfNull(endpoint);
        return await servers.Ollama.LoadedAsync(LocalServerAddress.Root(endpoint), endpoint.Token, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override Uri ChatBaseOf(Uri address) => new(LocalServerAddress.Root(address), "v1/");
}
