using TMConcept.Core.Chat;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;

namespace TMConcept.Providers.Endpoints;

/// <summary>
/// One kind of user-added local server (<see cref="EndpointKind"/>; 0.1.83, code layout: before, if/else and switch on the kind in
/// <see cref="EndpointChatTransport"/> and <see cref="LocalServerAddress"/>): where its OpenAI-compatible API is, how a model on it is
/// called and which models it has in memory. One sealed class per kind, from the container; the transport looks it up by the saved kind.
/// </summary>
public interface ILocalServerKind
{
    /// <summary>The kind it serves.</summary>
    EndpointKind Kind { get; }

    /// <summary>The base of the OpenAI-compatible API of a saved endpoint of this kind (its address is checked when it is saved).</summary>
    Uri ChatBase(LocalEndpoint endpoint);

    /// <summary>The chat client of <paramref name="model"/> on <paramref name="endpoint"/>.</summary>
    IChatClient CreateChat(ILocalServerSet servers, LocalEndpoint endpoint, EndpointModel? saved, CatalogModel model, string token);

    /// <summary>The models the server has in memory now (empty for a kind without such a list).</summary>
    Task<IReadOnlyList<LoadedServerModel>> LoadedAsync(ILocalServerSet servers, LocalEndpoint endpoint, CancellationToken cancellationToken);
}
