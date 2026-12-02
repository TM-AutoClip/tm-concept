namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicScore"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicScore
{
    /// <summary>The tempo (quarter notes a minute).</summary>
    int Bpm { get; }

    /// <summary>The ticks of a quarter note.</summary>
    int TicksPerQuarter { get; }

    /// <summary>The quarter notes of a bar (4 = 4/4).</summary>
    int BeatsPerBar { get; }

    /// <summary>How many bars the piece has.</summary>
    int Bars { get; }

    /// <summary>The instruments.</summary>
    IReadOnlyList<ScoreTrack> Tracks { get; }

    /// <summary>The tick the piece ends on.</summary>
    int EndTick { get; }

    /// <summary>How long the piece is (seconds, without the instruments' fading tail).</summary>
    double Seconds { get; }
}
