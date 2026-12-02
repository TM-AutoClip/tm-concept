namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchPlan"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchPlan
{
    /// <summary>See <see cref="ResearchPlan.Subject"/>.</summary>
    string Subject { get; }

    /// <summary>See <see cref="ResearchPlan.Languages"/>.</summary>
    IReadOnlyList<string> Languages { get; }

    /// <summary>See <see cref="ResearchPlan.SearchLanguages"/>.</summary>
    IReadOnlyList<string> SearchLanguages { get; }

    /// <summary>See <see cref="ResearchPlan.Queries"/>.</summary>
    IReadOnlyList<ResearchPlannedQuery> Queries { get; }
}
