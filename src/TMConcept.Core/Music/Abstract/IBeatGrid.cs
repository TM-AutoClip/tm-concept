namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="BeatGrid"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IBeatGrid
{
    /// <summary>Beats per minute (70–170).</summary>
    double Bpm { get; }

    /// <summary>The first beat (seconds from the track's start, below one beat).</summary>
    double FirstBeatSeconds { get; }

    /// <summary>Seconds of one beat.</summary>
    double BeatSeconds { get; }

    /// <summary>Seconds of one bar (four beats).</summary>
    double BarSeconds { get; }
}
