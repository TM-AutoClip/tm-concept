using TMConcept.Core.Costs;
using TMConcept.Core.Documents;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Interest;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The plan of a concept run (0.1.88, big classes 3: moved unchanged out of <see cref="ConceptGenerator"/>). Estimate (no network): prompt
/// tokens from the text; output = count × the profile's measured average ± 15 % (the measured tokens already include thinking), or before
/// the first run count × the size expected from the target length × the thinking share of the chosen effort
/// (<see cref="IConceptOutputBudget.ThinkingShare"/>); a batch never costs more output than its max_tokens. Batches are as large as fit the
/// batch's max_tokens at the high end of that output (20 at most; 0.1.7 sent 20 whatever the length and effort, so a long Turkish profile at
/// effort high was cut off after about eight).
/// </summary>
public sealed class ConceptRunPlanner(IEnumerable<IConceptSource> sources, IConceptStore concepts, IRunStore runs, IEmbeddingStore embeddings,
    IPromptMemorySource memory, IInterestReader interest, ICostCalculator costs, IConceptOutputBudget outputBudget, IConceptBatchPrompt prompts,
    IContentLanguageProvider languages, Videos.IJobShape shape) : IConceptRunPlanner
{
    /// <summary>Band around a measured per-concept output (it already contains the thinking tokens).</summary>
    public static readonly (double Low, double High) MeasuredBand = (0.85, 1.15);

    /// <summary>Tokens of one concept's title and summary in English (other languages: <see cref="OutputLanguage.EmbeddingTokenFactor"/>; Turkish about twice).</summary>
    public const int EmbeddingTokensPerConcept = 80;

    /// <summary>Earlier concepts embedded per batch at most when the meaning check is turned on or its model changes.</summary>
    public const int BackfillLimit = 300;

    private readonly IReadOnlyList<IConceptSource> _sources = [.. sources];

    /// <inheritdoc />
    /// <remarks>
    /// 0.1.21: "Konu öner", "Fikirden", "Belgelerden"; the page's choice is the brief, the generator only asks which registered source takes it.
    /// </remarks>
    public IConceptSource SourceOf(ConceptBrief brief)
    {
        ArgumentNullException.ThrowIfNull(brief);
        return _sources.FirstOrDefault(s => s.Handles(brief)) ?? throw new InvalidOperationException($"No concept source takes a {brief.GetType().Name}.");
    }

    /// <inheritdoc />
    /// <remarks><paramref name="focus"/>: the chosen focus line, empty = none; <paramref name="effort"/>: the chosen effort, empty = automatic.</remarks>
    public async Task<CostEstimate> EstimateAsync(Profile profile, ConceptBrief brief, string focus, Models.CatalogModel model, string effort,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(brief);
        ArgumentNullException.ThrowIfNull(model);
        var count = brief.Count;
        var source = SourceOf(brief);
        var past = await memory.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
        var (perConcept, band) = await OutputPerConceptAsync(profile, model, effort, cancellationToken).ConfigureAwait(false);
        var roof = outputBudget.MaxOutputTokens(model);
        var total = CostEstimate.Zero;
        var first = true;
        var offset = 0;
        var high = perConcept * band.High;
        var guide = prompts.Guide(profile, model);
        var types = prompts.Types(profile, brief);
        var channel = await interest.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
        var planned = source.BatchSize(brief, model, Math.Min(outputBudget.BatchSize(roof, high), guide.MaxConceptsPerCall), high);
        while (offset < count)
        {
            var asked = Math.Min(planned, count - offset);
            var (prompt, batch, batchRoof, size) = await prompts.PrepareAsync(source, new ConceptPromptInput(profile, past, brief.ExtraPrompt, asked, focus,
                brief.Topics(offset, asked), brief.Grounded ? DocumentGrounding.Empty : null, guide, null, types, channel), brief, model, offset, high, true, null,
                cancellationToken)
                .ConfigureAwait(false);
            planned = Math.Min(planned, size);
            offset += size;
            var system = costs.Tokens(prompt.System, profile.ContentLanguage);
            var user = costs.Tokens(prompt.User, profile.ContentLanguage) + batch.EstimatedTokens;
            var output = size * perConcept;
            total = total.Plus(costs.EstimateChat(model, system + user, first ? 0 : system, (long)Math.Min(output * band.Low, batchRoof),
                (long)Math.Min(output * band.High, batchRoof)));
            first = false;
        }

        return total;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Title and summary of every new concept are embedded once (about <see cref="EmbeddingTokensPerConcept"/> tokens each), and so are the
    /// profile's earlier concepts that have no vector of this model yet (the backfill: up to <see cref="BackfillLimit"/> per batch of 20; 0.1.6
    /// left them out of the estimate). A local model costs nothing, but the backfill count is still returned: embedding hundreds of earlier
    /// concepts takes a while on this computer.
    /// </remarks>
    public async Task<(CostEstimate Estimate, int Backfill)> EstimateEmbeddingAsync(Profile profile, Models.CatalogModel model, int count,
        CancellationToken cancellationToken, int batchSize = ConceptLimits.BatchSize)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(model);
        count = Math.Clamp(count, ConceptLimits.CountMin, ConceptLimits.CountMax);
        // Plan 0.1.92: the run writes in the direction chosen now and compares only with that direction's concepts.
        var history = await concepts.HistoryAsync(profile.Id, shape.FormatOf(new Videos.JobShapeSource(profile, null)), cancellationToken).ConfigureAwait(false);
        var embedded = (await embeddings.ListAsync(profile.Id, model.Id, cancellationToken).ConfigureAwait(false)).Select(e => e.ConceptId).ToHashSet();
        var missing = history.Count(h => !embedded.Contains(h.Id));
        var backfill = Math.Min(missing, BackfillLimit * Batches(count, batchSize).Count());
        if (model.Origin == ModelOrigin.Local)
        {
            return (CostEstimate.Zero, backfill);
        }

        var tokens = (count + backfill) * (long)Math.Ceiling(EmbeddingTokensPerConcept * languages.Of(profile.ContentLanguage).EmbeddingTokenFactor);
        var usd = tokens * model.InputUsd / 1_000_000m;
        return (new CostEstimate(usd, usd, tokens, 0, 0), backfill);
    }

    /// <inheritdoc />
    /// <remarks>As many as fit the batch's max_tokens at the high end of the expected output per concept (thinking included), so a full batch is not cut off by its own roof.</remarks>
    public async Task<int> BatchSizeAsync(Profile profile, Models.CatalogModel model, string effort, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(model);
        var (perConcept, band) = await OutputPerConceptAsync(profile, model, effort, cancellationToken).ConfigureAwait(false);
        return Math.Min(outputBudget.BatchSize(outputBudget.MaxOutputTokens(model), perConcept * band.High), prompts.Guide(profile, model).MaxConceptsPerCall);
    }

    /// <inheritdoc />
    public async Task<int> BatchSizeAsync(Profile profile, ConceptBrief brief, Models.CatalogModel model, string effort, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(brief);
        ArgumentNullException.ThrowIfNull(model);
        var fitting = await BatchSizeAsync(profile, model, effort, cancellationToken).ConfigureAwait(false);
        var (perConcept, band) = await OutputPerConceptAsync(profile, model, effort, cancellationToken).ConfigureAwait(false);
        return SourceOf(brief).BatchSize(brief, model, fitting, perConcept * band.High);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The profile's measured average ± 15 % (it already holds the thinking), or before the first run the size expected from the target length
    /// × the thinking share of <paramref name="effort"/>.
    /// </remarks>
    public async Task<(double PerConcept, (double Low, double High) Band)> OutputPerConceptAsync(Profile profile, Models.CatalogModel model, string effort,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var average = await runs.AverageConceptOutputTokensAsync(profile.Id, cancellationToken).ConfigureAwait(false);
        return average > 0
            ? (average, MeasuredBand)
            : (outputBudget.TokensPerConcept(profile.ContentLanguage, shape.SecondsOf(new Videos.JobShapeSource(profile, null))), outputBudget.ThinkingShare(model, effort ?? string.Empty));
    }

    /// <summary>Batch sizes of a count at the largest batch (20, 20, …, rest).</summary>
    public static IEnumerable<int> Batches(int count) => Batches(count, ConceptLimits.BatchSize);

    /// <summary>Batch sizes of a count with <paramref name="size"/> per batch (size, size, …, rest; the size is kept within 1–20).</summary>
    public static IEnumerable<int> Batches(int count, int size)
    {
        size = Math.Clamp(size, 1, ConceptLimits.BatchSize);
        for (var left = count; left > 0; left -= size)
        {
            yield return Math.Min(left, size);
        }
    }
}
