namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchCandidates"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchCandidates
{
    /// <summary>See <see cref="ResearchCandidates.Plan"/>.</summary>
    ResearchPlan Plan { get; }

    /// <summary>See <see cref="ResearchCandidates.Candidates"/>.</summary>
    IReadOnlyList<ResearchCandidate> Candidates { get; }

    /// <summary>See <see cref="ResearchCandidates.Failures"/>.</summary>
    IReadOnlyList<ResearchFailure> Failures { get; }

    /// <summary>See <see cref="ResearchCandidates.Cut"/>.</summary>
    bool Cut { get; }
}
