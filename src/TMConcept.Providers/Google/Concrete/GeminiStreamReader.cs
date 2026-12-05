using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using TMConcept.Core.Chat;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.Google;

/// <summary>
/// Reads a Gemini answer (plan 0.1.98) line by line while it streams (<c>streamGenerateContent?alt=sse</c>: one
/// <c>data: {GenerateContentResponse}</c> per chunk, no end marker), or a plain JSON body (an object, or the array a stream without
/// <c>alt=sse</c> sends). The text parts of the first candidate are joined; thought parts (<c>"thought": true</c>) are left out. The
/// <c>finishReason</c> and <c>promptFeedback.blockReason</c> are kept, the usage is the last <c>usageMetadata</c> (it is cumulative). An
/// <c>error</c> object is kept with its HTTP code. An unreadable line (or an unreadable plain body) is skipped and counted. <see cref="Answer"/> can be read at any time: after
/// a broken stream it holds what had arrived.
/// </summary>
public sealed class GeminiStreamReader : IStreamLineReader
{
    private readonly StringBuilder _text = new();
    private readonly StringBuilder _plain = new();
    private string _finish = string.Empty;
    private string _block = string.Empty;
    private ChatUsage _usage = ChatUsage.Zero;
    private (int Status, string Raw)? _error;
    private int _skipped;
    private bool _events;
    private bool _plainBody;
    private bool _plainRead;

    /// <summary>Characters of visible text read so far (0 while the model only thinks).</summary>
    public int TextLength => _text.Length;

    /// <inheritdoc />
    public string Text => _text.ToString();

    /// <inheritdoc />
    public void Add(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (_plainBody)
        {
            _plain.Append(line).Append('\n');
            return;
        }

        var data = line.TrimEnd('\r');
        var start = data.TrimStart();
        if (!_events && (start.StartsWith('{') || start.StartsWith('[')))
        {
            // Not an event stream: a plain JSON answer (an error body, or an answer without alt=sse).
            _plainBody = true;
            _plain.Append(data).Append('\n');
            return;
        }

        if (!data.StartsWith("data:", StringComparison.Ordinal))
        {
            return;
        }

        _events = true;
        data = data[5..].Trim();
        if (data.Length == 0)
        {
            return;
        }

        try
        {
            Read(JsonNode.Parse(data));
        }
        catch (JsonException)
        {
            // Counted: the client writes a warning (a lost text chunk would cut the answer).
            _skipped++;
        }
    }

    /// <summary>What has been read so far.</summary>
    public GeminiAnswer Answer()
    {
        if (_plainBody && !_plainRead)
        {
            // Read once: the answer may be asked for more than once (a broken stream's catch, then the client).
            _plainRead = true;
            JsonNode? node;
            try
            {
                node = JsonNode.Parse(_plain.ToString());
            }
            catch (JsonException)
            {
                // A body cut short or not JSON: counted like an unreadable stream line; with no finish reason the client calls it incomplete.
                _skipped++;
                node = null;
            }

            foreach (var chunk in node is JsonArray chunks ? chunks : [node])
            {
                Read(chunk);
            }
        }

        return new GeminiAnswer(_text.ToString(), _finish, _block, _usage, _error, _events && !_plainBody, _skipped);
    }

    /// <summary>Reads a whole streamed (SSE) or plain JSON Gemini answer at once.</summary>
    public static GeminiAnswer Parse(string body)
    {
        ArgumentNullException.ThrowIfNull(body);
        var reader = new GeminiStreamReader();
        foreach (var line in body.Split('\n'))
        {
            reader.Add(line);
        }

        return reader.Answer();
    }

    private void Read(JsonNode? chunk)
    {
        if (chunk is null)
        {
            return;
        }

        if (chunk["error"] is { } error)
        {
            var status = JsonRead.Long(error["code"]);
            _error = (status is >= 400 and < 600 ? (int)status : 502, new JsonObject { ["error"] = error.DeepClone() }.ToJsonString());
            return;
        }

        var candidate = chunk["candidates"] is JsonArray { Count: > 0 } candidates ? candidates[0] : null;
        foreach (var part in candidate?["content"]?["parts"] as JsonArray ?? [])
        {
            if (!IsThought(part))
            {
                _text.Append(JsonRead.Text(part?["text"]));
            }
        }

        _finish = JsonRead.Text(candidate?["finishReason"]) is { Length: > 0 } finish ? finish : _finish;
        _block = JsonRead.Text(chunk["promptFeedback"]?["blockReason"]) is { Length: > 0 } block ? block : _block;
        if (chunk["usageMetadata"] is { } usage)
        {
            var prompt = JsonRead.Long(usage["promptTokenCount"]);
            var cached = JsonRead.Long(usage["cachedContentTokenCount"]);
            var output = JsonRead.Long(usage["candidatesTokenCount"]) + JsonRead.Long(usage["thoughtsTokenCount"]);
            _usage = new ChatUsage(Math.Max(_usage.Input, Math.Max(0, prompt - cached)), Math.Max(_usage.CacheRead, cached), 0,
                Math.Max(_usage.Output, output));
        }
    }

    private static bool IsThought(JsonNode? part) => part?["thought"] is JsonValue value && value.TryGetValue<bool>(out var thought) && thought;
}
