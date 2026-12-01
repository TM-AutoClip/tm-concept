using System.Text.Json.Nodes;

namespace TMConcept.Providers.Common;

/// <summary>The error body of a provider with nothing beyond the common shapes (every provider until one needs more).</summary>
public sealed class StandardErrorReader : ProviderErrorReaderBase
{
    /// <inheritdoc />
    protected override string? Extra(JsonNode? node) => null;
}
