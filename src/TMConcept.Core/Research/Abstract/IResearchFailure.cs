namespace TMConcept.Core.Research;

/// <summary>The read side of <see cref="ResearchFailure"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchFailure
{
    /// <summary>See <see cref="ResearchFailure.Source"/>.</summary>
    string Source { get; }

    /// <summary>See <see cref="ResearchFailure.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="ResearchFailure.Detail"/>.</summary>
    string Detail { get; }
}
