using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Documents;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The scene check of a batch's concepts (<see cref="Scenes.ISceneFormat.Check"/>) and its one repair (20 Nov 2026; 0.1.88, big classes 3:
/// moved unchanged out of <see cref="ConceptGenerator"/>): the concepts that fail are sent back together with their findings (the batch's own
/// system part, so the cache is read; a documents run gets its documents and passages again), streamed like the batch so a slow model is not
/// cut by a single time limit. The answers are matched to the concepts by title (<see cref="ConceptRepairMatch"/>, never by position alone),
/// and a repaired concept replaces its original when it has fewer findings (its document numbers kept when it names none). A cut-off answer
/// still gives its complete concepts; a failed call keeps the originals; what either charged is counted, and a cancel counts the prompt as an
/// estimate like the batch.
/// </summary>
public sealed class ConceptSceneRepair(Scenes.ISceneFormat format, IConceptPrompts prompts, IConceptBatchPrompt batchPrompt, IConceptResponseParser responseParser,
    IConceptRunCharge charge, ILogger<ConceptSceneRepair> logger) : IConceptSceneRepair
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ParsedConcept>> RepairAsync(IChatClient client, ConceptRequest request, Run run, ConceptPrompt prompt,
        List<ParsedConcept> concepts, DocumentGrounding? grounding, int maxTokens, string label, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(concepts);
        var profile = request.Profile;

        // The batch's own guide (plan 0.1.90 review): its seconds are the ones its prompt asked for, read once from the job shape.
        var guide = batchPrompt.Guide(profile, request.Model.Model);
        var seconds = guide.Seconds;
        IReadOnlyList<SceneProblem> Check(ParsedConcept concept) => format.Check(concept.Content, profile.ContentLanguage, seconds);
        var failing = concepts.Select((c, i) => (Index: i, Problems: Check(c))).Where(f => f.Problems.Count > 0).ToList();
        if (failing.Count == 0)
        {
            return concepts;
        }

        // Only the numbers and the findings are logged: the titles come from the model.
        logger.LogWarning("Concept run {Run}: {Count} of {Total} concepts failed the scene check ({Problems}); asking for one repair", run.Id, failing.Count,
            concepts.Count, string.Join(" | ", failing.Select(f => (f.Index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ": "
                + string.Join("; ", f.Problems))));
        var user = prompts.BuildRepair(profile, [.. failing.Select(f => new ConceptRepairItem(concepts[f.Index], f.Problems))], grounding, guide);
        string? answer = null;
        try
        {
            var response = await client.SendAsync(new ChatRequest(prompt.System, user, CacheSystem: true, Schema: prompt.Schema, MaxOutputTokens: maxTokens,
                Effort: request.Model.Effort, Stream: true), cancellationToken).ConfigureAwait(false);
            charge.Charge(run, request, response.Usage, response.ReportedCostUsd);
            answer = response.Text;
        }
        catch (ProviderException ex)
        {
            if (ex.ChargedUsage is { } charged)
            {
                charge.Charge(run, request, charged, null);
            }

            if (ex.IsTruncated && ex.PartialText.Length > 0)
            {
                logger.LogWarning("Concept run {Run}: the scene repair was cut off ({Code}); its complete concepts are used", run.Id, ex.Code);
                answer = ex.PartialText;
            }
            else
            {
                logger.LogWarning("Concept run {Run}: the scene repair failed ({Code}); the concepts are kept as they are", run.Id, ex.Code);
            }
        }
        catch (OperationCanceledException)
        {
            charge.ChargeCanceled(run, request, prompt.System, user);
            throw;
        }

        if (answer is not null)
        {
            var sent = failing.Select(f => concepts[f.Index]).ToList();
            var pairs = ConceptRepairMatch.Match(sent, responseParser.Parse(answer, label).Concepts);
            var unmatched = 0;
            for (var i = 0; i < failing.Count; i++)
            {
                if (pairs[i] is not { } fixedConcept)
                {
                    unmatched++;
                    continue;
                }

                if (Check(fixedConcept).Count < failing[i].Problems.Count)
                {
                    var kept = fixedConcept.Sources.Count > 0 ? fixedConcept : fixedConcept with { Sources = sent[i].Sources };
                    concepts[failing[i].Index] = kept.ConceptType.Length > 0 ? kept : kept with { ConceptType = sent[i].ConceptType };
                }
            }

            if (unmatched > 0)
            {
                logger.LogWarning("Concept run {Run}: {Unmatched} concepts got no matching answer in the scene repair; they are kept as they were", run.Id,
                    unmatched);
            }
        }

        var missing = concepts.Count(c => Check(c).Count > 0);
        if (missing > 0)
        {
            logger.LogWarning("Concept run {Run}: {Missing} concepts still fail the scene check after the repair; they are kept with a warning", run.Id, missing);
        }
        else
        {
            logger.LogInformation("Concept run {Run}: the scene repair fixed every concept", run.Id);
        }

        return concepts;
    }
}
