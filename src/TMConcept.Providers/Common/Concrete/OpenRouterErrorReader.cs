using System.Text.Json.Nodes;

namespace TMConcept.Providers.Common;

/// <summary>
/// OpenRouter's error body: the message is often only "Provider returned error"; the upstream provider's name and its own answer stand in
/// <c>error.metadata.provider_name</c> and <c>error.metadata.raw</c> (1 Dec 2026, plan G5; the shape is from OpenRouter's error page and
/// was not seen in a real answer yet, so a body without it reads as the standard one).
/// </summary>
public sealed class OpenRouterErrorReader : ProviderErrorReaderBase
{
    /// <inheritdoc />
    protected override string? Extra(JsonNode? node)
    {
        if (node?["error"]?["metadata"] is not JsonObject metadata)
        {
            return null;
        }

        var parts = new List<string>();
        if (Field(metadata, "provider_name") is { Length: > 0 } name)
        {
            parts.Add("upstream " + name);
        }

        if (Field(metadata, "raw") is { Length: > 0 } raw)
        {
            parts.Add(raw);
        }

        return parts.Count == 0 ? null : string.Join(": ", parts);
    }
}
