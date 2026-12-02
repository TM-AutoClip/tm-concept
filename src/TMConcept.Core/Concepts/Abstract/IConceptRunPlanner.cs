using TMConcept.Core.Costs;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The plan of a concept run before anything is paid (0.1.88, big classes 3: a part of the concept generator): the source of a brief, the
/// estimates, the batch sizes and the expected output of one concept.
/// </summary>
public interface IConceptRunPlanner
{
    /// <summary>The source that handles <paramref name="brief"/>; none is a programming error.</summary>
    IConceptSource SourceOf(ConceptBrief brief);

    /// <summary>The estimate of a run of <paramref name="brief"/>: every batch's prompt as the run sends it.</summary>
    Task<CostEstimate> EstimateAsync(Profile profile, ConceptBrief brief, string focus, Models.CatalogModel model, string effort,
        CancellationToken cancellationToken);

    /// <summary>The estimate of the semantic duplicate check and how many earlier concepts it embeds first (the backfill).</summary>
    Task<(CostEstimate Estimate, int Backfill)> EstimateEmbeddingAsync(Profile profile, Models.CatalogModel model, int count,
        CancellationToken cancellationToken, int batchSize = ConceptLimits.BatchSize);

    /// <summary>Concepts per batch for <paramref name="model"/> at <paramref name="effort"/> (20 at most).</summary>
    Task<int> BatchSizeAsync(Profile profile, Models.CatalogModel model, string effort, CancellationToken cancellationToken);

    /// <summary>Concepts per batch of <paramref name="brief"/>: what the answer limit allows, lowered by the brief's source when it needs to.</summary>
    Task<int> BatchSizeAsync(Profile profile, ConceptBrief brief, Models.CatalogModel model, string effort, CancellationToken cancellationToken);

    /// <summary>The expected output of one concept and its band.</summary>
    Task<(double PerConcept, (double Low, double High) Band)> OutputPerConceptAsync(Profile profile, Models.CatalogModel model, string effort,
        CancellationToken cancellationToken);
}
