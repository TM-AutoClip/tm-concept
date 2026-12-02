namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="QualityRound"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IQualityRound
{
    /// <summary>The round's number (1-based).</summary>
    int Round { get; }

    /// <summary>The findings that counted (after round <see cref="QualityLimits.PolishRounds"/> only blockers).</summary>
    List<QualityFinding> Findings { get; }

    /// <summary>The scenes repaired after this review (empty: none).</summary>
    List<int> Repaired { get; }
}
