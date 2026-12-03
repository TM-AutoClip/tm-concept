namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="PreparedMusic"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPreparedMusic
{
    /// <summary>The copy in the work folder (full path).</summary>
    string File { get; }

    /// <summary>The track's length.</summary>
    long DurationMs { get; }

    /// <summary>Its line in <see cref="VideoFolders.AssetsFile"/>.</summary>
    AssetEntry Entry { get; }

    /// <summary>The library track is chosen later by the concept (0.1.45, C4): the library is installed, <see cref="File"/> is still empty and <see cref="VideoMusicStep.SettleAsync"/> chooses from the scene plan's music hints.</summary>
    bool Automatic { get; }

    /// <summary>The music is made for this video (0.1.46, C5): the model with its key, checked before anything is paid for; the piece is made in <see cref="VideoMusicStep.SettleAsync"/> after the narration (<see cref="Automatic"/> is also set, so the scene plan writes its hints).</summary>
    Models.ResolvedModel? Generate { get; }

    /// <summary>See <see cref="PreparedMusic.Guide"/>.</summary>
    Music.IMusicGuide? Guide { get; }

    /// <summary>How the track is laid under the video (0.1.45, F7 + F8; null = as it is, from its start, looped when short).</summary>
    MusicPlacement? Placement { get; }
}
