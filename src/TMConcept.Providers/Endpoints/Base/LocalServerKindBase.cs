using TMConcept.Core.Chat;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;

namespace TMConcept.Providers.Endpoints;

/// <summary>The common part of the local server kinds: the saved address is read once, and the OpenAI-compatible chat they share.</summary>
public abstract class LocalServerKindBase : ILocalServerKind
{
    /// <inheritdoc />
    public abstract EndpointKind Kind { get; }

    /// <inheritdoc />
    public Uri ChatBase(LocalEndpoint endpoint)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        if (!EndpointAddress.TryParse(endpoint.BaseUrl, out var address))
        {
            throw new InvalidOperationException("The local server's address is not a valid http or https address.");
        }

        return ChatBaseOf(address);
    }

    /// <inheritdoc />
    public abstract IChatClient CreateChat(ILocalServerSet servers, LocalEndpoint endpoint, EndpointModel? saved, CatalogModel model, string token);

    /// <inheritdoc />
    public abstract Task<IReadOnlyList<LoadedServerModel>> LoadedAsync(ILocalServerSet servers, LocalEndpoint endpoint, CancellationToken cancellationToken);

    /// <summary>The base of the OpenAI-compatible API for a saved address of this kind.</summary>
    protected abstract Uri ChatBaseOf(Uri address);

    /// <summary>The OpenAI-compatible chat client of <paramref name="model"/> on <paramref name="endpoint"/> (<see cref="EndpointProvider"/>).</summary>
    protected IChatClient OpenAIChat(ILocalServerSet servers, LocalEndpoint endpoint, EndpointModel? saved, CatalogModel model, string token)
    {
        ArgumentNullException.ThrowIfNull(servers);
        return new EndpointProvider(endpoint, saved, this, servers.Transport, servers.Http, servers.Logger).CreateChat(model, token);
    }
}
