using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using TMConcept.Core.Providers;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.OpenAICompatible;

/// <inheritdoc cref="IModelListReader" />
public sealed class ModelListReader(IProviderHttp http) : IModelListReader
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ReadIdsAsync(Uri address, string apiKey, ProviderCall call, Func<JsonObject, bool> keep,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(address);
        ArgumentException.ThrowIfNullOrEmpty(apiKey);
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(keep);
        var reply = await http.SendAsync(() =>
        {
            var request = new HttpRequestMessage(HttpMethod.Get, address);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            return request;
        }, call, apiKey, cancellationToken).ConfigureAwait(false);
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(reply.Body);
        }
        catch (JsonException ex)
        {
            throw new ProviderException(call.Provider + " returned a model list that could not be read.", ex) { Code = "http", RequestId = reply.RequestId };
        }

        if (root?["data"] is not JsonArray items)
        {
            throw new ProviderException(call.Provider + " returned no model list.") { Code = "http", RequestId = reply.RequestId };
        }

        return
        [
            .. items.OfType<JsonObject>().Where(keep)
                .Select(i => i["id"] is JsonValue id && id.TryGetValue<string>(out var text) ? text.Trim() : string.Empty)
                .Where(id => id.Length > 0)
                .Distinct(StringComparer.Ordinal),
        ];
    }
}
