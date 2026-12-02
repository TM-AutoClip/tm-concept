namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="ScoreTraits"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IScoreTraits
{
    /// <summary>The mood.</summary>
    ScoreMood Mood { get; }

    /// <summary>The style (the instruments).</summary>
    ScoreStyle Style { get; }

    /// <summary>The scale colour (null = the mood's major or minor).</summary>
    ScoreStyle? Flavor { get; }

    /// <summary>The tempo.</summary>
    int Bpm { get; }
}
