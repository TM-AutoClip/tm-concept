using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Models;
using TMConcept.Core.Providers;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.Google;

/// <summary>
/// Gemini chat with the user's own Google AI Studio key (plan 0.1.98) through Gemini's own format, not its OpenAI-compatible address: the
/// native <c>POST v1beta/models/{model}:streamGenerateContent?alt=sse</c> is the documented one, and its answer says why it stopped
/// (<c>finishReason</c>, <c>promptFeedback.blockReason</c>) and what was billed (<c>usageMetadata</c>, thinking included) in fields this client
/// reads exactly. Always streamed (a long answer has no single time limit). The system text goes in <c>systemInstruction</c>, images as
/// <c>inlineData</c> before the text; a schema as <c>responseMimeType: application/json</c> + <c>responseJsonSchema</c>; the request's output
/// limit (lowered to the model's) as <c>maxOutputTokens</c>; a chosen effort the model accepts as <c>thinkingConfig.thinkingLevel</c>. No
/// sampling parameters. When Gemini rejects an optional field with a 400 that names it, the request goes once more without the optional fields
/// (the parser tolerates a loose answer); any other 400 (a wrong key, a region refusal) is the failure as it came. <c>MAX_TOKENS</c> (with the partial text), a block (<c>SAFETY</c>, <c>RECITATION</c>…, or a blocked prompt), an error
/// object in the stream, no candidate and a stream without a finish reason are errors with the billed usage. Every answer writes one log
/// line: model, raw finish reason, the limit and thinking level sent, the tokens, the request id and the time (never the prompt or the key,
/// which goes in a header, never in the address). The progress gets sent → thinking → writing → done.
/// </summary>
public sealed class GeminiChatClient(IProviderRequests provider, IProviderHttp http, CatalogModel model, string apiKey, ILogger logger) : IChatClient
{
    // Gemini reads these image types inline (GIF is not one of them).
    private static readonly HashSet<string> ImageTypes = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp", "image/heic", "image/heif" };

    // Fields an older or smaller model may not know, and the words of a 400 that names one of them: after such a 400 (and only then) the
    // request goes once more without all of them (one retry; a model that knows neither must not fail twice).
    private static readonly (string Field, string[] Marks)[] Optional =
    [
        ("responseJsonSchema", ["responseJsonSchema", "response_json_schema"]),
        ("thinkingConfig", ["thinking"]),
    ];

    // Finish reasons that mean the model or Google's filters refused (the text, if any, is not an answer).
    private static readonly HashSet<string> Refusals = new(StringComparer.Ordinal)
    {
        "SAFETY", "RECITATION", "BLOCKLIST", "PROHIBITED_CONTENT", "SPII", "IMAGE_SAFETY", "LANGUAGE",
    };

    /// <inheritdoc />
    public CatalogModel Model { get; } = model;

    /// <summary>The request body (pure; tests read it).</summary>
    public JsonObject Body(ChatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var parts = new JsonArray();
        foreach (var image in (request.Images ?? []).Where(i => ImageTypes.Contains(i.MimeType)))
        {
            parts.Add((JsonNode)new JsonObject
            {
                ["inlineData"] = new JsonObject { ["mimeType"] = image.MimeType, ["data"] = Convert.ToBase64String(image.Data) },
            });
        }

        parts.Add((JsonNode)new JsonObject { ["text"] = request.User });
        var config = new JsonObject();
        if (request.MaxOutputTokens > 0)
        {
            config["maxOutputTokens"] = Model.MaxOutputTokens > 0 ? Math.Min(request.MaxOutputTokens, Model.MaxOutputTokens) : request.MaxOutputTokens;
        }

        if (request.Schema is not null)
        {
            config["responseMimeType"] = "application/json";
            config["responseJsonSchema"] = request.Schema.DeepClone();
        }

        if (request.Effort.Length > 0 && Model.Efforts.Contains(request.Effort))
        {
            config["thinkingConfig"] = new JsonObject { ["thinkingLevel"] = request.Effort };
        }

        var body = new JsonObject
        {
            ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = request.System }) },
            ["contents"] = new JsonArray(new JsonObject { ["role"] = "user", ["parts"] = parts }),
        };
        if (config.Count > 0)
        {
            body["generationConfig"] = config;
        }

        return body;
    }

    /// <inheritdoc />
    public async Task<ChatResponse> SendAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        var body = Body(request);
        var watch = Stopwatch.StartNew();
        var progress = new ChatProgressReporter(request.Progress, TimeProvider.System);
        var call = provider.Call(Model.Id).WithImages(request.Images);
        GeminiAnswer answer;
        StreamReply reply;
        try
        {
            (answer, reply) = await AnswerAsync(body, call, progress, cancellationToken).ConfigureAwait(false);
        }
        catch (ProviderException ex) when (ex.Code == "bad_request" && body["generationConfig"] is JsonObject config && Rejected(ex, config).Count > 0)
        {
            var rejected = Rejected(ex, config);
            logger.LogWarning("{Provider} {Model}: the 400 named an optional field; sending once more without {Fields}", provider.Name, Model.Id,
                string.Join(", ", rejected));
            foreach (var field in rejected)
            {
                config.Remove(field);
            }

            (answer, reply) = await AnswerAsync(body, call, progress, cancellationToken).ConfigureAwait(false);
        }

        progress.Done(answer.Text);
        var requestId = reply.RequestId;
        if (answer.SkippedEvents > 0)
        {
            logger.LogWarning("{Provider} {Model}: {Count} stream chunk(s) could not be read and were skipped (request {RequestId})", provider.Name, Model.Id,
                answer.SkippedEvents, Shown(requestId));
        }

        if (answer.Error is { } error)
        {
            throw http.Failure(provider.Call(Model.Id), error.Status, error.Raw, requestId, apiKey, answer.Usage);
        }

        var sent = body["generationConfig"];
        var ok = answer.FinishReason == "STOP" && answer.BlockReason.Length == 0;
        logger.Log(ok ? LogLevel.Information : LogLevel.Warning,
            "{Provider} {Model}: finish reason {FinishReason}, block {Block}, maxOutputTokens {MaxTokens}, thinking {Thinking}, tokens in {Input} / out {Output} / cache read {CacheRead}, request {RequestId}, {Ms} ms",
            provider.Name, Model.Id, answer.FinishReason.Length > 0 ? answer.FinishReason : "-", answer.BlockReason.Length > 0 ? answer.BlockReason : "-",
            sent?["maxOutputTokens"]?.ToJsonString() ?? "-", JsonRead.Text(sent?["thinkingConfig"]?["thinkingLevel"]) is { Length: > 0 } level ? level : "automatic",
            answer.Usage.Input, answer.Usage.Output, answer.Usage.CacheRead, Shown(requestId), watch.ElapsedMilliseconds);
        if (ok)
        {
            return new ChatResponse(answer.Text, answer.Usage, null, answer.FinishReason, requestId);
        }

        throw Outcome(answer) switch
        {
            "refusal" => Charged("refusal", answer, requestId, string.Empty),
            "truncated" => Charged("truncated", answer, requestId, answer.Text),
            _ => Charged("incomplete", answer, requestId, answer.Text),
        };
    }

    /// <summary>
    /// The optional fields <paramref name="config"/> carries when the 400 <paramref name="failure"/> names one of them; empty when it names
    /// none (a wrong key or a region refusal is not retried).
    /// </summary>
    private static List<string> Rejected(ProviderException failure, JsonObject config)
    {
        var sent = Optional.Where(o => config.ContainsKey(o.Field)).ToList();
        return sent.Any(o => o.Marks.Any(m => failure.Message.Contains(m, StringComparison.OrdinalIgnoreCase))) ? sent.Select(o => o.Field).ToList() : [];
    }

    /// <summary>What a finish other than a clean <c>STOP</c> means: a block or a refusal, a cut answer, or an answer that did not end.</summary>
    private static string Outcome(GeminiAnswer answer) =>
        answer.BlockReason.Length > 0 || Refusals.Contains(answer.FinishReason) ? "refusal"
        : answer.FinishReason == "MAX_TOKENS" ? "truncated"
        : "incomplete";

    private ProviderException Charged(string code, GeminiAnswer answer, string requestId, string partial) =>
        new($"{provider.Name}: the answer was not complete ({code}).")
        {
            Code = code,
            ChargedUsage = answer.Usage.Prompt > 0 || answer.Usage.Output > 0 ? answer.Usage : null,
            RequestId = requestId,
            PartialText = partial,
            StopReason = answer.BlockReason.Length > 0 ? answer.BlockReason : answer.FinishReason,
        };

    private static string Shown(string requestId) => requestId.Length > 0 ? requestId : "-";

    /// <summary>Sends the body once as a stream and reads it; a stream that broke after billed tokens fails with what arrived.</summary>
    private async Task<(GeminiAnswer Answer, StreamReply Reply)> AnswerAsync(JsonObject body, ProviderCall call, ChatProgressReporter progress,
        CancellationToken cancellationToken)
    {
        var json = body.ToJsonString();
        var address = new Uri(provider.Address, "models/" + Uri.EscapeDataString(Model.Id) + ":streamGenerateContent?alt=sse");
        var reader = new GeminiStreamReader();
        progress.Sent();
        try
        {
            var reply = await http.StreamAsync(() =>
            {
                var message = new HttpRequestMessage(HttpMethod.Post, address) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
                provider.Authorize(message, apiKey);
                return message;
            }, call, apiKey, line =>
            {
                reader.Add(line);
                progress.Line(reader.TextLength, () => reader.Text);
            }, cancellationToken).ConfigureAwait(false);
            return (reader.Answer(), reply);
        }
        catch (ProviderException ex) when (ex.Code is "timeout" or "network" && reader.Answer() is { Streamed: true } partial
            && (partial.Usage.Prompt > 0 || partial.Usage.Output > 0))
        {
            // The stream broke after it started: what arrived until then was billed, so the failure carries it.
            throw new ProviderException(ex.Message, ex) { Code = ex.Code, RequestId = ex.RequestId, ChargedUsage = partial.Usage, PartialText = partial.Text };
        }
    }
}
