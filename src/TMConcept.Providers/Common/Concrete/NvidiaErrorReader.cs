using System.Text.Json.Nodes;

namespace TMConcept.Providers.Common;

/// <summary>
/// NVIDIA's API error bodies (plan 0.1.96): the chat answers use OpenAI's <c>error.message</c>, the hosted functions behind them answer as an
/// RFC 9457 problem (<c>title</c>, <c>status</c>, <c>detail</c>: "Function '…': Not found for account '…'"). The common shapes read the
/// message or the detail; the problem's <c>title</c> is added when it says something the detail does not.
/// </summary>
public sealed class NvidiaErrorReader : ProviderErrorReaderBase
{
    /// <inheritdoc />
    protected override string? Extra(JsonNode? node)
    {
        if (Field(node, "title") is not { Length: > 0 } title || Field(node, "detail") is not { } detail)
        {
            return null;
        }

        return detail.Contains(title, StringComparison.OrdinalIgnoreCase) ? null : title;
    }
}
