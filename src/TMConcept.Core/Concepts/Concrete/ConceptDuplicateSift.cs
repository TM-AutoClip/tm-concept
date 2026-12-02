using Microsoft.Extensions.Logging;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The duplicate check of a concept batch (0.1.88, big classes 3: moved out of <see cref="ConceptGenerator"/>, which kept the new vectors in a
/// field of its own until the batch was saved; they now come back with the verdicts). The local check throws away duplicates and marks
/// similar ones; layer 3 (optional) embeds the candidates that passed it, compares them with the stored vectors of the profile and with each
/// other, drops duplicates and marks similar ones. A failure only skips the semantic layer for the batch: it is logged with its cause and
/// reported back so the page can tell the user.
/// </summary>
public sealed class ConceptDuplicateSift(IDuplicateCheck duplicateCheck, ISemanticCheck semanticCheck, IEmbeddingStore embeddings, IEmbeddingService embedder,
    ILogger<ConceptDuplicateSift> logger) : IConceptDuplicateSift
{
    /// <inheritdoc />
    public async Task<(IReadOnlyList<DuplicateVerdict> Verdicts, bool Skipped, IReadOnlyList<ConceptEmbedding> Vectors)> SiftAsync(ConceptRequest request, Run run,
        IReadOnlyList<DuplicateSubject> candidates, IReadOnlyList<DuplicateSubject> history, Func<Guid, Guid, bool> soft, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(candidates);
        var verdicts = request.LocalCheck
            ? duplicateCheck.Sift(candidates, history, request.Profile.ContentLanguage, soft)
            : candidates.Select(c => new DuplicateVerdict(c, DuplicateResult.None)).ToList();
        return await SemanticAsync(request, run, verdicts, history, soft, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Layer 3: the semantic check of the candidates the local check accepted, and the vectors of those it keeps.</summary>
    private async Task<(IReadOnlyList<DuplicateVerdict> Verdicts, bool Skipped, IReadOnlyList<ConceptEmbedding> Vectors)> SemanticAsync(ConceptRequest request,
        Run run, IReadOnlyList<DuplicateVerdict> verdicts, IReadOnlyList<DuplicateSubject> history, Func<Guid, Guid, bool> soft, CancellationToken cancellationToken)
    {
        if (request.Embedding is not { } model || verdicts.All(v => !v.Result.Accepted))
        {
            return (verdicts, false, []);
        }

        try
        {
            var stored = await embeddings.ListAsync(request.Profile.Id, model.Model.Id, cancellationToken).ConfigureAwait(false);
            var byId = history.ToDictionary(h => h.Id);
            var pool = stored.Where(e => byId.ContainsKey(e.ConceptId)).Select(e => (Subject: byId[e.ConceptId], Vector: semanticCheck.FromBytes(e.Vector))).ToList();
            await BackfillAsync(request, run, model, history, pool, cancellationToken).ConfigureAwait(false);
            var candidates = verdicts.Where(v => v.Result.Accepted).ToList();
            var result = await embedder.EmbedAsync(model, candidates.Select(v => semanticCheck.Text(v.Subject.Title, v.Subject.Summary)).ToList(), cancellationToken)
                .ConfigureAwait(false);
            run.ActualUsd += result.Tokens * model.Model.InputUsd / 1_000_000m;
            var output = new List<DuplicateVerdict>();
            var keep = new List<ConceptEmbedding>();
            var index = 0;
            foreach (var verdict in verdicts)
            {
                if (!verdict.Result.Accepted)
                {
                    output.Add(verdict);
                    continue;
                }

                var vector = result.Vectors[index++];
                // The hard and the soft earlier concepts are weighed apart: a duplicate of a made video is never hidden behind a retryable one.
                var semantic = semanticCheck.Check(vector, pool, other => soft(verdict.Subject.Id, other));

                var chosen = semantic.Kind == DuplicateKind.Duplicate || (semantic.Kind == DuplicateKind.Similar && verdict.Result.Kind == DuplicateKind.New)
                    ? semantic : verdict.Result;
                output.Add(verdict with { Result = chosen });
                if (chosen.Accepted)
                {
                    pool.Add((verdict.Subject, vector));
                    keep.Add(new ConceptEmbedding
                    {
                        ConceptId = verdict.Subject.Id,
                        ProfileId = request.Profile.Id,
                        Model = model.Model.Id,
                        Dimensions = vector.Length,
                        Vector = semanticCheck.ToBytes(vector),
                    });
                }
            }

            return (output, false, keep);
        }
        catch (Exception ex) when (ex is ProviderException or InvalidOperationException or ArgumentException)
        {
            logger.LogWarning(ex, "Semantic duplicate check skipped for this batch ({Provider}/{Model})", model.Model.Provider, model.Model.Id);
            return (verdicts, true, []);
        }
    }

    /// <summary>
    /// The earlier concepts of the profile that have no vector of this model yet (made before the meaning check was turned on, or with
    /// another model) are embedded now, the newest <see cref="ConceptRunPlanner.BackfillLimit"/> per batch (each batch reads the stored vectors
    /// again, so the next batch goes on with the older ones), and stored; so the check compares with them too.
    /// </summary>
    private async Task BackfillAsync(ConceptRequest request, Run run, Models.ResolvedModel model, IReadOnlyList<DuplicateSubject> history,
        List<(DuplicateSubject Subject, float[] Vector)> pool, CancellationToken cancellationToken)
    {
        var known = pool.Select(p => p.Subject.Id).ToHashSet();
        var missing = history.Where(h => !known.Contains(h.Id)).OrderByDescending(h => h.Number).Take(ConceptRunPlanner.BackfillLimit).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        var result = await embedder.EmbedAsync(model, missing.Select(h => semanticCheck.Text(h.Title, h.Summary)).ToList(), cancellationToken).ConfigureAwait(false);
        run.ActualUsd += result.Tokens * model.Model.InputUsd / 1_000_000m;
        var rows = new List<ConceptEmbedding>();
        for (var i = 0; i < missing.Count; i++)
        {
            pool.Add((missing[i], result.Vectors[i]));
            rows.Add(new ConceptEmbedding
            {
                ConceptId = missing[i].Id,
                ProfileId = request.Profile.Id,
                Model = model.Model.Id,
                Dimensions = result.Vectors[i].Length,
                Vector = semanticCheck.ToBytes(result.Vectors[i]),
            });
        }

        await embeddings.SaveAsync(rows, CancellationToken.None).ConfigureAwait(false);
        logger.LogInformation("Meaning check: {Count} earlier concepts without a vector of {Model} were embedded ({Tokens} tokens)", rows.Count,
            model.Model.Id, result.Tokens);
    }
}
