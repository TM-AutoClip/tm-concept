using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// A file the user chose ("Kendi dosyam"; its licence is the user's responsibility): the choice keeps only the path; every video copies the file
/// into its version folder when it starts, so a new version of that video uses the same music. The page checks the file before the start.
/// </summary>
public sealed class OwnFileMusicSource(IMusicFileCopier copier, IMusicAssetEntries assetEntries) : MusicSourceHandlerBase
{
    /// <inheritdoc />
    public override MusicSource Source => MusicSource.OwnFile;

    /// <inheritdoc />
    public override int Order => 5;

    /// <inheritdoc />
    public override MusicInputs Inputs => MusicInputs.Levels | MusicInputs.File;

    /// <inheritdoc />
    public override IEnumerable<VideoStyleProblem> Check(VideoMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);
        return string.IsNullOrWhiteSpace(music.File) ? [VideoStyleProblem.MusicFileMissing] : [];
    }

    /// <inheritdoc />
    public override async Task<PreparedMusic?> PrepareAsync(VideoMusic music, string work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(music);
        return await copier.CopyAsync(music.File, assetEntries.Own(music, music.File), "the template's file", work, cancellationToken).ConfigureAwait(false);
    }
}
