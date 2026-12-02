namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="ScoreInstruments"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IScoreInstruments
{
    /// <summary>The held chords.</summary>
    int Pad { get; }

    /// <summary>The broken chords.</summary>
    int Arpeggio { get; }

    /// <summary>The bass.</summary>
    int Bass { get; }

    /// <summary>The tune (-1 = none).</summary>
    int Lead { get; }

    /// <summary>The drums.</summary>
    ScoreDrums Drums { get; }
}
