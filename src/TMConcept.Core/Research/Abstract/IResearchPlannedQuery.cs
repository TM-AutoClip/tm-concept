namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchPlannedQuery"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchPlannedQuery
{
    /// <summary>See <see cref="ResearchPlannedQuery.BackendId"/>.</summary>
    string BackendId { get; }

    /// <summary>See <see cref="ResearchPlannedQuery.Query"/>.</summary>
    ResearchQuery Query { get; }
}
