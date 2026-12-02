using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.ConceptTypes;
using TMConcept.Core.Costs;
using TMConcept.Core.Documents;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Interest;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.PromptStyles;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>Writes a profile's concepts with a model in batches, estimates their cost and sizes the batches (code layout: callers depend on this contract).</summary>
public interface IConceptGenerator
{
    /// <summary>
    /// The source that handles <paramref name="brief"/> (0.1.21: "Konu öner", "Fikirden", "Belgelerden"; the page's choice is the brief, the
    /// generator only asks which registered source takes it). None is a programming error.
    /// </summary>
    IConceptSource SourceOf(ConceptBrief brief);

    /// <summary>
    /// The estimate of a run of <paramref name="brief"/> (<paramref name="focus"/>: the chosen focus line, empty = none;
    /// <paramref name="effort"/>: the chosen effort, empty = automatic): every batch's prompt as <see cref="GenerateAsync"/> sends it.
    /// </summary>
    Task<CostEstimate> EstimateAsync(Profile profile, ConceptBrief brief, string focus, Models.CatalogModel model, string effort, CancellationToken cancellationToken);

    /// <summary>
    /// The estimate of the semantic duplicate check: title and summary of every new concept are embedded once (about
    /// <see cref="EmbeddingTokensPerConcept"/> tokens each), and so are the profile's earlier concepts that have no vector of this model yet
    /// (the backfill: up to <see cref="BackfillLimit"/> per batch of 20; 0.1.6 left them out of the estimate). A local model costs nothing,
    /// but the backfill count is still returned: embedding hundreds of earlier concepts takes a while on this computer.
    /// </summary>
    Task<(CostEstimate Estimate, int Backfill)> EstimateEmbeddingAsync(Profile profile, Models.CatalogModel model, int count, CancellationToken cancellationToken, int batchSize = ConceptLimits.BatchSize);

    /// <summary>
    /// Concepts per batch for <paramref name="model"/> at <paramref name="effort"/>: as many as fit the batch's max_tokens at the high end of
    /// the expected output per concept (thinking included), so a full batch is not cut off by its own roof (20 at most).
    /// </summary>
    Task<int> BatchSizeAsync(Profile profile, Models.CatalogModel model, string effort, CancellationToken cancellationToken);

    /// <summary>Concepts per batch of <paramref name="brief"/>: what the answer limit allows, lowered by the brief's source when it needs to.</summary>
    Task<int> BatchSizeAsync(Profile profile, ConceptBrief brief, Models.CatalogModel model, string effort, CancellationToken cancellationToken);

    /// <summary>
    /// Generates in batches; <paramref name="progress"/> gets every saved batch, <paramref name="live"/> the steps of each batch's model call
    /// (sent, thinking, writing with the complete concepts so far, done).
    /// </summary>
    Task<ConceptRunResult> GenerateAsync(ConceptRequest request, IProgress<ConceptBatch>? progress, IProgress<ConceptCallProgress>? live, CancellationToken cancellationToken);
}
