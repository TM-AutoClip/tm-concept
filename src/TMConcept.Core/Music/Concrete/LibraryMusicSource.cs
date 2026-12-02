using Microsoft.Extensions.Logging;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// A track of the app's ready library (C4, 0.1.45): picked by the user (a track of the library, or one picked from an Openverse search and
/// downloaded), or chosen by each video's concept from its scene plan's music hints. A picked track is copied into the work folder when the
/// video starts; a library chosen by the concept is only checked to be installed (the music step chooses after the scene plan).
/// </summary>
public sealed class LibraryMusicSource(IMusicLibrary library, IMusicFileCopier copier, IMusicAssetEntries assetEntries,
    ILogger<LibraryMusicSource> logger) : MusicSourceHandlerBase
{
    /// <inheritdoc />
    public override MusicSource Source => MusicSource.Library;

    /// <inheritdoc />
    public override int Order => 2;

    /// <inheritdoc />
    public override MusicInputs Inputs => MusicInputs.Levels | MusicInputs.LibraryTrack;

    /// <inheritdoc />
    /// <remarks>0.1.45: a track picked from an Openverse search keeps its download's path; without one it cannot be used.</remarks>
    public override IEnumerable<VideoStyleProblem> Check(VideoMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);
        return music.Track is { } track && track.Id.StartsWith(MusicLibraryRules.OpenversePrefix, StringComparison.Ordinal) && string.IsNullOrWhiteSpace(track.File)
            ? [VideoStyleProblem.MusicFileMissing]
            : [];
    }

    /// <inheritdoc />
    public override async Task<PreparedMusic?> PrepareAsync(VideoMusic music, string work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(music);
        if (music.Track is { } picked)
        {
            var file = picked.Id.StartsWith(MusicLibraryRules.OpenversePrefix, StringComparison.Ordinal) ? picked.File : library.FileOf(picked);
            if (file is null)
            {
                logger.LogError(Activity.LogEvents.OnScreen, "The template's library track {Track} is not on this computer (the music library is not installed); the video is stopped",
                    picked.Title);
                throw new VideoException("The music library is not installed: " + picked.Title) { Code = "music" };
            }

            return await copier.CopyAsync(file, assetEntries.Track(picked, file), "the template's track", work, cancellationToken).ConfigureAwait(false);
        }

        if (!library.Ready)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The template's music comes from the library, which is not installed; the video is stopped");
            throw new VideoException("The music library is not installed.") { Code = "music" };
        }

        logger.LogInformation("Background music: a library track chosen by the concept");
        return new PreparedMusic(string.Empty, 0, new AssetEntry { Kind = AssetKinds.Music }) { Automatic = true };
    }

    /// <inheritdoc />
    protected override MusicTrack? TrackOf(MusicFormValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.LibraryTrack;
    }
}
