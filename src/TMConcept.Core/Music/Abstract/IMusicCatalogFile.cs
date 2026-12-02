namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicCatalogFile"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicCatalogFile
{
    /// <summary>Its format (<see cref="MusicLibraryRules.CatalogSchema"/>).</summary>
    int Schema { get; }

    /// <summary>Its version: the library's folder on disk, so a new list is a new install.</summary>
    string Version { get; }

    /// <summary>Where the data was read.</summary>
    string Source { get; }

    /// <summary>The tracks.</summary>
    List<MusicTrack> Tracks { get; }
}
