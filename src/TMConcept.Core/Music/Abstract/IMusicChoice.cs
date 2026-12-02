namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicChoice"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicChoice
{
    /// <summary>The track.</summary>
    MusicTrack Track { get; }

    /// <summary>How well it fits (higher is better).</summary>
    int Score { get; }

    /// <summary>No track had the asked style: the nearest style was taken.</summary>
    bool Nearest { get; }
}
