namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="MusicTrackOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IMusicTrackOption
{
    /// <summary>See <see cref="MusicTrackOption.Track"/>.</summary>
    Core.Music.MusicTrack? Track { get; }

    /// <summary>See <see cref="MusicTrackOption.Label"/>.</summary>
    string Label { get; }

    /// <summary>See <see cref="MusicTrackOption.Detail"/>.</summary>
    string Detail { get; }
}
