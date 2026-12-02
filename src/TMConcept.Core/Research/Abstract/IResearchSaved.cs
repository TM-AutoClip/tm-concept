using TMConcept.Core.Documents;

namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchSaved"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchSaved
{
    /// <summary>See <see cref="ResearchSaved.Documents"/>.</summary>
    IReadOnlyList<SourceDocument> Documents { get; }

    /// <summary>See <see cref="ResearchSaved.Added"/>.</summary>
    IReadOnlyList<Guid> Added { get; }

    /// <summary>See <see cref="ResearchSaved.Skipped"/>.</summary>
    IReadOnlyList<ResearchFailure> Skipped { get; }

    /// <summary>See <see cref="ResearchSaved.Bytes"/>.</summary>
    long Bytes { get; }

    /// <summary>See <see cref="ResearchSaved.Cut"/>.</summary>
    bool Cut { get; }
}
