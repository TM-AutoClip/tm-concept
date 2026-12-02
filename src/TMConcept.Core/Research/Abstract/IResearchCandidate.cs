namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchCandidate"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchCandidate
{
    /// <summary>See <see cref="ResearchCandidate.Hit"/>.</summary>
    ResearchHit Hit { get; }

    /// <summary>See <see cref="ResearchCandidate.Picked"/>.</summary>
    bool Picked { get; }
}
