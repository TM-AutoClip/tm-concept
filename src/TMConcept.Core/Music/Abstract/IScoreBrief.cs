namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="ScoreBrief"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IScoreBrief
{
    /// <summary>The prompt (the music page's own words, Turkish or English, or the video's English prompt).</summary>
    string Prompt { get; }

    /// <summary>The length asked for.</summary>
    int Seconds { get; }

    /// <summary>The tempo (null = the mood's or the prompt's tempo word).</summary>
    int? Bpm { get; }

    /// <summary>The seed: the same brief with the same seed gives the same piece.</summary>
    int Seed { get; }
}
