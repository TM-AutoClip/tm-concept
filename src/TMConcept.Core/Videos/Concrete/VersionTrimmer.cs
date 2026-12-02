using Microsoft.Extensions.Logging;
using TMConcept.Core.DiskSpace;
using TMConcept.Core.Paths;

namespace TMConcept.Core.Videos;

/// <summary>
/// <see cref="IVersionTrimmer"/>: a trim takes the engine project with its scene images, the narration clips and the music copy of the version
/// (the video, the thumbnail, <c>cover.*</c>, subtitles, texts, notes, the asset record and the checks stay).
/// </summary>
public sealed class VersionTrimmer(IFolderDiscard discard, IVideoStore videos, IAppPaths paths, IVersionFolders folders, ILogger<VersionTrimmer> logger,
    IDiskSizes diskSizes)
    : VersionTrimmerBase(discard, videos, paths, folders, logger, diskSizes)
{
    /// <inheritdoc />
    protected override IReadOnlyList<string> TrimmedParts => [VideoFolders.Source, VideoFolders.Audio, VideoFolders.Music];
}
