namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="CriticScore"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ICriticScore
{
    /// <summary>See <see cref="CriticScore.Heading"/>.</summary>
    string Heading { get; }

    /// <summary>See <see cref="CriticScore.Score"/>.</summary>
    int Score { get; }

    /// <summary>See <see cref="CriticScore.Note"/>.</summary>
    string Note { get; }

    /// <summary>Scored below <see cref="QualityLimits.CriticPass"/>: "does not pass" (a report only, nothing is stopped).</summary>
    bool Fails { get; }
}
