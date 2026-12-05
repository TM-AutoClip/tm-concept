using System.Text.Json.Nodes;

namespace TMConcept.Providers.Common;

/// <summary>
/// The common error body shapes: <c>error.message</c>, a plain <c>error</c>, <c>detail</c> or <c>message</c>; a body that is not JSON is the
/// detail itself. A provider adds what its own body carries beyond that (<see cref="Extra"/>), written after the message in brackets.
/// </summary>
public abstract class ProviderErrorReaderBase : IProviderErrorReader
{
    /// <inheritdoc />
    public string Detail(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return string.Empty;
        }

        JsonNode? node;
        try
        {
            node = JsonNode.Parse(body);
        }
        catch (System.Text.Json.JsonException)
        {
            return body;
        }

        var main = Field(node, "error", "message") ?? Field(node, "error") ?? Field(node, "detail") ?? Field(node, "message") ?? body;
        return Extra(node) is { Length: > 0 } extra ? main + " (" + extra + ")" : main;
    }

    /// <inheritdoc />
    public virtual string? Code(int status, string body) => null;

    /// <summary>The body as JSON; null when it is empty or not JSON.</summary>
    protected static JsonNode? Json(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(body);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    /// <summary>What this provider's body tells beyond the message; null or empty: nothing.</summary>
    protected abstract string? Extra(JsonNode? node);

    /// <summary>A field's text: a value as it is, an object or an array as JSON; <paramref name="inner"/> reads one level deeper.</summary>
    protected static string? Field(JsonNode? node, string name, string? inner = null)
    {
        if (node is not JsonObject obj || !obj.TryGetPropertyValue(name, out var value) || value is null)
        {
            return null;
        }

        if (inner is null)
        {
            return value is JsonValue ? value.ToString() : value.ToJsonString();
        }

        return value is JsonObject child && child.TryGetPropertyValue(inner, out var nested) && nested is not null ? nested.ToString() : null;
    }
}
