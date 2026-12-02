using Microsoft.Extensions.Logging;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.Endpoints;

/// <summary>The local server parts of one <see cref="EndpointChatTransport"/>, handed to its server kinds.</summary>
public sealed class LocalServerSet(EndpointTransport transport, ProviderHttp http, LocalServerHttp servers, OllamaServer ollama, LmStudioServer lmStudio,
    ILogger logger) : ILocalServerSet
{
    /// <inheritdoc />
    public EndpointTransport Transport { get; } = transport;

    /// <inheritdoc />
    public ProviderHttp Http { get; } = http;

    /// <inheritdoc />
    public LocalServerHttp Servers { get; } = servers;

    /// <inheritdoc />
    public OllamaServer Ollama { get; } = ollama;

    /// <inheritdoc />
    public LmStudioServer LmStudio { get; } = lmStudio;

    /// <inheritdoc />
    public ILogger Logger { get; } = logger;
}
