namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The read side of <see cref="MusicTrackOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its
/// own); music 3: an entry of a searchable list too (its title and its line are searched).
/// </summary>
public interface IMusicTrackOption : ISearchOption
{
    /// <summary>See <see cref="MusicTrackOption.Track"/>.</summary>
    Core.Music.MusicTrack? Track { get; }
}
