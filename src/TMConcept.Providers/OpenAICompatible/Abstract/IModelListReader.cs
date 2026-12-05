using System.Text.Json.Nodes;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.OpenAICompatible;

/// <summary>
/// Reads a model list in the shape of OpenAI's <c>GET models</c> (<c>{"data": [{"id": …}, …]}</c>) with a key (plan 0.1.97: one reader for
/// every list, so a fix of the reading reaches them all; NVIDIA's models of a key and OpenRouter's free models use it). A caller keeps only
/// its own filter.
/// </summary>
public interface IModelListReader
{
    /// <summary>
    /// The ids of the models at <paramref name="address"/> that <paramref name="keep"/> takes, read with <paramref name="apiKey"/> in a bearer
    /// header: trimmed, without empty ids or duplicates, in the list's order. An answer that cannot be read or has no list is a failure
    /// (<see cref="Core.Providers.ProviderException"/>, <c>http</c>).
    /// </summary>
    Task<IReadOnlyList<string>> ReadIdsAsync(Uri address, string apiKey, ProviderCall call, Func<JsonObject, bool> keep,
        CancellationToken cancellationToken);
}
