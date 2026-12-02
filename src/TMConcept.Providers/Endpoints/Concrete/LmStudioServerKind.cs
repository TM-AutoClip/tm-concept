using TMConcept.Core.Chat;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;

namespace TMConcept.Providers.Endpoints;

/// <summary>
/// LM Studio 0.4+: the OpenAI-compatible chat under <c>/v1</c> with the model loaded first at the chosen context
/// (<see cref="LmStudioChatClient"/>); memory and unload through its own <c>/api/v1</c>.
/// </summary>
public sealed class LmStudioServerKind : LocalServerKindBase
{
    /// <inheritdoc />
    public override EndpointKind Kind => EndpointKind.LmStudio;

    /// <inheritdoc />
    public override IChatClient CreateChat(ILocalServerSet servers, LocalEndpoint endpoint, EndpointModel? saved, CatalogModel model, string token)
    {
        ArgumentNullException.ThrowIfNull(servers);
        return new LmStudioChatClient(OpenAIChat(servers, endpoint, saved, model, token), endpoint, token, servers.LmStudio);
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<LoadedServerModel>> LoadedAsync(ILocalServerSet servers, LocalEndpoint endpoint,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(servers);
        ArgumentNullException.ThrowIfNull(endpoint);
        return await servers.LmStudio.LoadedAsync(LocalServerAddress.Root(endpoint), endpoint.Token, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override Uri ChatBaseOf(Uri address) => new(LocalServerAddress.Root(address), "v1/");
}
