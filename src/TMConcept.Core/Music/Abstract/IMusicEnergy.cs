namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicEnergy"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicEnergy
{
    /// <summary>The RMS of every window, in order.</summary>
    IReadOnlyList<double> Rms { get; }

    /// <summary>The window's length.</summary>
    double WindowSeconds { get; }

    /// <summary>The track's length the windows cover.</summary>
    double Seconds { get; }
}
