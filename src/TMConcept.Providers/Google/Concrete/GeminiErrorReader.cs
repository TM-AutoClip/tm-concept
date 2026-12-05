using System.Text.Json.Nodes;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.Google;

/// <summary>
/// The Gemini API's error body (plan 0.1.98; Google's <c>{"error": {"code", "message", "status", "details": [{"reason"}]}}</c>). Two answers
/// say more than their status: a wrong or revoked key is 400 <c>INVALID_ARGUMENT</c> with the reason <c>API_KEY_INVALID</c> (not 401), so it
/// is <c>auth</c>; the free tier used from a region where only the paid tier may be used (the EEA, the UK, Switzerland) is 400
/// <c>FAILED_PRECONDITION</c> "User location is not supported", so it is <see cref="LocationCode"/> (its text: add billing in AI Studio).
/// The reason, when the message does not already name it, is added for the log line.
/// </summary>
public sealed class GeminiErrorReader : ProviderErrorReaderBase
{
    /// <summary>The failure code of the region refusal (<c>provider.fail.location.google</c>).</summary>
    public const string LocationCode = "location.google";

    /// <inheritdoc />
    public override string? Code(int status, string body)
    {
        var node = Json(body);
        if (Reasons(node).Contains("API_KEY_INVALID", StringComparer.Ordinal))
        {
            return "auth";
        }

        return Field(node, "error", "status") == "FAILED_PRECONDITION"
            && Field(node, "error", "message") is { } message && message.Contains("location", StringComparison.OrdinalIgnoreCase)
            ? LocationCode
            : null;
    }

    /// <inheritdoc />
    protected override string? Extra(JsonNode? node)
    {
        var message = Field(node, "error", "message") ?? string.Empty;
        var reasons = Reasons(node).Where(r => !message.Contains(r, StringComparison.Ordinal)).ToList();
        return reasons.Count > 0 ? string.Join(", ", reasons) : null;
    }

    private static IReadOnlyList<string> Reasons(JsonNode? node) =>
        (node?["error"]?["details"] as JsonArray ?? [])
            .Select(d => d is JsonObject detail ? Field(detail, "reason") : null)
            .OfType<string>()
            .Where(r => r.Length > 0)
            .ToList();
}
