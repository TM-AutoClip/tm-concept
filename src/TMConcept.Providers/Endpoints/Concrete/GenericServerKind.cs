using TMConcept.Core.Chat;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;

namespace TMConcept.Providers.Endpoints;

/// <summary>Any OpenAI-compatible server (Lemonade, llama-server, vLLM, a remote service): its saved address is its API, no load control.</summary>
public sealed class GenericServerKind : LocalServerKindBase
{
    /// <inheritdoc />
    public override EndpointKind Kind => EndpointKind.Generic;

    /// <inheritdoc />
    public override IChatClient CreateChat(ILocalServerSet servers, LocalEndpoint endpoint, EndpointModel? saved, CatalogModel model, string token) =>
        OpenAIChat(servers, endpoint, saved, model, token);

    /// <inheritdoc />
    public override Task<IReadOnlyList<LoadedServerModel>> LoadedAsync(ILocalServerSet servers, LocalEndpoint endpoint, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LoadedServerModel>>([]);

    /// <inheritdoc />
    protected override Uri ChatBaseOf(Uri address) => address;
}
