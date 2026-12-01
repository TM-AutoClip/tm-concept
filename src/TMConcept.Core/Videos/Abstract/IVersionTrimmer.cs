namespace TMConcept.Core.Videos;

/// <summary>
/// "Yalnız videoyu tut" for an older version of a made video (0.1.76, plan L4; the developer 1 Dec 2026: every file leak is fixed). The
/// version's re-make material — the engine project with its scene images (<see cref="VideoFolders.Source"/>), the narration clips
/// (<see cref="VideoFolders.Audio"/>) and the music copy (<see cref="VideoFolders.Music"/>) — is deleted for good; the video, the thumbnail and
/// any <c>cover.*</c>, the subtitles, the texts, a copy of the render input (the scene texts) and the version's notes stay. The newest
/// version of a video is never trimmed (it is the one a new version starts from). A trimmed version carries <see cref="VideoFolders.VideoOnlyFile"/> (no database change) and cannot be made again
/// or fixed. This is user data: the caller asks first, with the size and "cannot be undone".
/// </summary>
public interface IVersionTrimmer
{
    /// <summary>Whether <paramref name="versionFolder"/> was trimmed to its video.</summary>
    bool IsVideoOnly(string versionFolder);

    /// <summary>
    /// Whether <paramref name="versionFolder"/> is the newest version of its video: the highest <c>vN</c> next to it that one of
    /// <paramref name="records"/> points at (0.1.76: a sibling folder no record names does not count). A folder no record points at is
    /// treated as the newest too (it is never trimmed).
    /// </summary>
    bool IsNewest(string versionFolder, IReadOnlyList<VideoRecord> records);

    /// <summary>What a trim of <paramref name="versionFolder"/> deletes now (the parts that exist; empty for the newest or a trimmed version).</summary>
    IReadOnlyList<string> Removable(string versionFolder, IReadOnlyList<VideoRecord> records);

    /// <summary>
    /// The render input of <paramref name="versionFolder"/> (the scene texts and timing): the project's own, or, for a version kept as video
    /// only, the copy the trim kept (<see cref="VideoFolders.TrimmedInputFile"/>). The file may not exist.
    /// </summary>
    string InputFileOf(string versionFolder);

    /// <summary>
    /// Trims <paramref name="versionFolder"/> (keeps a copy of the render input, deletes <see cref="Removable"/> for good, then writes the
    /// marker); the bytes freed. The newest check is made again against the video records of now: <see cref="InvalidOperationException"/> for
    /// the newest version; a part that cannot be deleted stops it before the marker is written.
    /// </summary>
    Task<long> TrimAsync(string versionFolder, CancellationToken cancellationToken);
}
