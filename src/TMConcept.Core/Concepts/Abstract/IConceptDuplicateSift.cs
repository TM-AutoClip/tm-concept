using TMConcept.Core.Duplicates;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>The duplicate check of a concept batch (0.1.88, big classes 3: a part of the concept generator).</summary>
public interface IConceptDuplicateSift
{
    /// <summary>
    /// The verdicts of <paramref name="candidates"/> against the profile's <paramref name="history"/>: the local check (when the request asks
    /// for it), then the optional semantic check. <paramref name="soft"/> tells which earlier concept a candidate may only be similar to (never
    /// thrown away for it). Returns the verdicts in the candidates' order, whether the semantic check was skipped, and the vectors of the
    /// accepted candidates to store with them.
    /// </summary>
    Task<(IReadOnlyList<DuplicateVerdict> Verdicts, bool Skipped, IReadOnlyList<ConceptEmbedding> Vectors)> SiftAsync(ConceptRequest request, Run run,
        IReadOnlyList<DuplicateSubject> candidates, IReadOnlyList<DuplicateSubject> history, Func<Guid, Guid, bool> soft, CancellationToken cancellationToken);
}
