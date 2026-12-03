using Microsoft.Extensions.Logging;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// A piece of the user's own collection ("Müziklerim", 0.1.54: made on the "Müzik üret" page or added there; music 3: made for another video
/// too): it needs its file; the file is copied into the work folder when the video starts. Music 3 (3 Dec 2026): the piece is read from the
/// collection as it is then (<see cref="IMyMusic.FindAsync"/>), not as the profile stored it, so a new name or a file replaced after an edit
/// outside the app is what the video gets; a piece that left the collection stops the video with <c>music</c>.
/// </summary>
public sealed class MyMusicSource(IMusicFileCopier copier, IMusicAssetEntries assetEntries, IMyMusic collection, ILogger<MyMusicSource> logger)
    : MusicSourceHandlerBase
{
    /// <inheritdoc />
    public override MusicSource Source => MusicSource.MyMusic;

    /// <inheritdoc />
    public override int Order => 3;

    /// <inheritdoc />
    public override MusicInputs Inputs => MusicInputs.Levels | MusicInputs.MyTrack;

    /// <inheritdoc />
    public override IEnumerable<VideoStyleProblem> Check(VideoMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);
        return music.Track is null || string.IsNullOrWhiteSpace(music.Track.File) ? [VideoStyleProblem.MusicFileMissing] : [];
    }

    /// <inheritdoc />
    public override async Task<PreparedMusic?> PrepareAsync(VideoMusic music, string work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(music);
        if (music.Track is not { } chosen)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "No piece of My music is chosen; the video is stopped");
            throw new VideoException("No piece of My music is chosen.") { Code = "music" };
        }

        if (await collection.FindAsync(chosen.Id, cancellationToken).ConfigureAwait(false) is not { } entry)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The piece {Title} is no longer in My music; the video is stopped", chosen.Title);
            throw new VideoException("The piece is no longer in My music: " + chosen.Title) { Code = "music" };
        }

        var mine = entry.Track;
        return await copier.CopyAsync(mine.File, assetEntries.Track(mine, mine.File), "my music", work, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override MusicTrack? TrackOf(MusicFormValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.MyTrack;
    }
}
