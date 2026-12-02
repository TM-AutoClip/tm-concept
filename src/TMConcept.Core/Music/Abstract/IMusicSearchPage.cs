namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicSearchPage"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicSearchPage
{
    /// <summary>The usable tracks of the page.</summary>
    IReadOnlyList<MusicTrack> Tracks { get; }

    /// <summary>The page (1-based).</summary>
    int Page { get; }

    /// <summary>How many pages there are.</summary>
    int PageCount { get; }

    /// <summary>Results left out because their licence does not allow commercial use and changes (or is not known).</summary>
    int Dropped { get; }
}
