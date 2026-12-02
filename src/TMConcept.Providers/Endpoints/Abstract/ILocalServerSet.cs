using Microsoft.Extensions.Logging;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.Endpoints;

/// <summary>What the local server kinds share for one transport: its HTTP layers, Ollama's and LM Studio's own APIs and the log.</summary>
public interface ILocalServerSet
{
    /// <summary>The local servers' transport.</summary>
    EndpointTransport Transport { get; }

    /// <summary>The provider HTTP layer (OpenAI-compatible calls).</summary>
    ProviderHttp Http { get; }

    /// <summary>The HTTP layer of the servers' own APIs.</summary>
    LocalServerHttp Servers { get; }

    /// <summary>Ollama's own API.</summary>
    OllamaServer Ollama { get; }

    /// <summary>LM Studio's own API.</summary>
    LmStudioServer LmStudio { get; }

    /// <summary>The log of the endpoint transport.</summary>
    ILogger Logger { get; }
}
