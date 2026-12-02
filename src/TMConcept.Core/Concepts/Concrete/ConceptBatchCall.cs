using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The model call of one concept batch and the reading of its answer (0.1.88, big classes 3: moved unchanged out of
/// <see cref="ConceptGenerator"/>). An answer without one readable concept is asked again (the same request, at most twice;
/// <see cref="IJsonAnswerRetry"/>). Every attempt is charged to the run. A cut-off answer is not asked again: its complete concepts are kept
/// and the run ends after this batch.
/// </summary>
public sealed class ConceptBatchCall(IJsonAnswerRetry retry, IConceptResponseParser responseParser, IConceptRunCharge charge, ILogger<ConceptBatchCall> logger)
    : IConceptBatchCall
{
    /// <inheritdoc />
    public async Task<(ConceptParseResult Parsed, ProviderException? Cut)> AskAsync(IChatClient client, ConceptRequest request, Run run,
        ConceptPrompt prompt, int maxTokens, string label, ConceptCallPlace place, IProgress<ConceptCallProgress>? live, Action<int> unreadable,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(unreadable);
        ProviderException? cut = null;
        IProgress<ChatProgress>? call = live is null
            ? null
            : new ForwardProgress<ChatProgress>(p => live.Report(new ConceptCallProgress(place.Batch, place.Batches, place.Size, p,
                Math.Min(place.Size, responseParser.CompleteCount(p.Text)))));
        var parsed = await retry.RunAsync($"Concept run {run.Id}: batch {place.Batch}", async (_, token) =>
        {
            string answer;
            cut = null;
            try
            {
                var response = await client.SendAsync(new ChatRequest(prompt.System, prompt.User, CacheSystem: true, Schema: prompt.Schema,
                    MaxOutputTokens: maxTokens,
                    Effort: request.Model.Effort, Stream: true, Progress: call), token).ConfigureAwait(false);
                charge.Charge(run, request, response.Usage, response.ReportedCostUsd);
                answer = response.Text;
            }
            catch (ProviderException ex) when (ex.ChargedUsage is { } charged)
            {
                charge.Charge(run, request, charged, null);
                if (!ex.IsTruncated || ex.PartialText.Length == 0)
                {
                    throw;
                }

                // The cut-off answer was paid for: keep the complete concepts before the cut, then stop the run.
                logger.LogWarning("Concept run {Run}: batch {Batch} was cut off ({Code}, stop reason {StopReason}, max_tokens {MaxTokens}, {Output} output tokens); keeping the complete concepts before the cut",
                    run.Id, place.Batch, ex.Code, ex.StopReason.Length > 0 ? ex.StopReason : "-", maxTokens, charged.Output);
                cut = ex;
                answer = ex.PartialText;
            }
            catch (OperationCanceledException)
            {
                charge.ChargeCanceled(run, request, prompt.System, prompt.User);
                throw;
            }

            var read = responseParser.Parse(answer, label);
            unreadable(read.Problems.Count);
            foreach (var problem in read.Problems)
            {
                logger.LogWarning("Concept run {Run}: {Problem}", run.Id, problem);
            }

            if (read.Concepts.Count == 0 && cut is not null)
            {
                throw cut;
            }

            return new JsonAttempt<ConceptParseResult>(read.Concepts.Count > 0 ? read : null, answer);
        }, logger, cancellationToken).ConfigureAwait(false);
        return (parsed, cut);
    }
}
