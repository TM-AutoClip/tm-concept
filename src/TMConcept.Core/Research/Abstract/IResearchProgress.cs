namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchProgress"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchProgress
{
    /// <summary>See <see cref="ResearchProgress.Stage"/>.</summary>
    ResearchStage Stage { get; }

    /// <summary>See <see cref="ResearchProgress.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="ResearchProgress.Done"/>.</summary>
    int Done { get; }

    /// <summary>See <see cref="ResearchProgress.Total"/>.</summary>
    int Total { get; }
}
