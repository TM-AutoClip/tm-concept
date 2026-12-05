using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicPromptTranslator" />
/// <remarks>
/// The texts go as one JSON list and come back as one (<c>{"items": [...]}</c>, the provider's structured answer where it has one); an answer
/// without exactly one text per sent text is refused, so the form never gets half a translation. The cheap calls' effort
/// (<see cref="IChatEffortPolicy"/>), a small answer: the texts are short (the prompt at most <see cref="MusicGenerationRules.MaxPromptCharacters"/>
/// characters).
/// </remarks>
public sealed class MusicPromptTranslator(IStepModelResolver models, IChatClientFactory chats, ICostCalculator costs, IRunStore runs, TimeProvider clock,
    IChatEffortPolicy efforts, ILogger<MusicPromptTranslator> logger) : IMusicPromptTranslator
{
    /// <summary>The most tokens of the answer (thinking included; lowered to the model's own limit).</summary>
    public const int OutputTokens = 4000;

    /// <summary>What the model is told.</summary>
    public const string Instruction =
        "You translate short descriptions of music into natural English for a music generation model. Keep the meaning, the musical terms, " +
        "instrument names, place names and proper names; add nothing, explain nothing. Answer only with JSON: {\"items\": [...]}, one English " +
        "text for each input item, in the same order.";

    // The texts as written (Turkish letters, not escape codes): fewer tokens, and the model reads them as the user wrote them.
    private static readonly JsonSerializerOptions Plain = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly JsonObject Schema = new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject { ["items"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } } },
        ["required"] = new JsonArray("items"),
        ["additionalProperties"] = false,
    };

    /// <inheritdoc />
    public async Task<IMusicTranslation> TranslateAsync(IReadOnlyList<string> texts, Profiles.ChoiceScope? scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(texts);
        var sent = texts.Select(t => t.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (sent.Count == 0)
        {
            return new MusicTranslation([.. texts.Select(_ => string.Empty)], 0, string.Empty);
        }

        var model = await models.ResolveForAsync(PipelineSteps.Concepts, scope, cancellationToken).ConfigureAwait(false);
        var user = new JsonObject { ["items"] = new JsonArray([.. sent.Select(t => (JsonNode?)JsonValue.Create(t))]) }.ToJsonString(Plain);
        var run = new Run
        {
            ProfileId = scope?.ProfileId,
            Kind = RunKind.MusicTranslation,
            Provider = model.Model.Provider,
            Model = model.Model.Id,
            KeyLabel = model.Key.Label,
            Requested = sent.Count,
            StartedAtUtc = clock.GetUtcNow(),
        };
        await runs.AddAsync(run, CancellationToken.None).ConfigureAwait(false);
        try
        {
            var client = chats.Create(model.Model, model.Key.Secret);
            var limit = model.Model.MaxOutputTokens > 0 ? Math.Min(OutputTokens, model.Model.MaxOutputTokens) : OutputTokens;
            var answer = await client.SendAsync(new ChatRequest(Instruction, user, Schema: Schema, MaxOutputTokens: limit,
                Effort: efforts.Cheap(model.Model)), cancellationToken).ConfigureAwait(false);
            run.ActualUsd = costs.Exact(model.Model, answer.Usage, answer.ReportedCostUsd);
            run.CostExact = true;
            run.InputTokens = answer.Usage.Input;
            run.OutputTokens = answer.Usage.Output;
            var items = ModelJson.StringItems(answer.Text, "items").Select(t => t.Trim()).ToList();
            if (items.Count != sent.Count || items.Any(t => t.Length == 0))
            {
                run.Status = RunStatus.Failed;
                run.Error = "parse";
                logger.LogWarning("The music prompt's translation came back with {Got} of {Sent} texts", items.Count, sent.Count);
                throw new MusicGenerationException("The translation came back incomplete; nothing was changed.") { Code = MusicFailure.Translation };
            }

            run.Accepted = items.Count;
            run.Status = RunStatus.Succeeded;
            var english = sent.Zip(items).ToDictionary(p => p.First, p => p.Second, StringComparer.Ordinal);
            logger.LogInformation("Music prompt translated by {Provider}/{Model}: {Count} texts, {Usd} USD", model.Model.Provider, model.Model.Id, items.Count, run.ActualUsd);
            return new MusicTranslation([.. texts.Select(t => english.GetValueOrDefault(t.Trim(), string.Empty))], run.ActualUsd, model.Model.Name);
        }
        catch (ProviderException ex)
        {
            // A refused or cut answer may still be billed.
            run.ActualUsd = ex.ChargedUsage is { } charged ? costs.Exact(model.Model, charged) : 0;
            run.CostExact = true;
            run.Status = RunStatus.Failed;
            run.Error = ex.Code;
            throw;
        }
        catch (OperationCanceledException)
        {
            // The prompt may already be billed: counted as an estimate, so the month's spending does not miss the call.
            run.ActualUsd = costs.Exact(model.Model, new ChatUsage(costs.Tokens(Instruction + user, "en"), 0, 0, 0));
            run.CostExact = false;
            run.Status = RunStatus.Canceled;
            run.Error = "canceled";
            throw;
        }
        finally
        {
            run.FinishedAtUtc = clock.GetUtcNow();
            await runs.UpdateAsync(run, CancellationToken.None).ConfigureAwait(false);
        }
    }
}
