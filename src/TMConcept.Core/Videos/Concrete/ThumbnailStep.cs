using TMConcept.Core.Media;

namespace TMConcept.Core.Videos;

/// <summary>
/// The thumbnail of the finished video (a version folder step, 0.1.88): without a frame that is not black there is none, and the record
/// gets a yellow warning (until 0.1.29 only a log line, and an empty video was "ready").
/// </summary>
public sealed class ThumbnailStep(IMediaTools media) : IAssemblyStep
{
    /// <inheritdoc />
    public async Task RunAsync(VersionAssembly assembly, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        assembly.Thumbnail = await media.ThumbnailAsync(assembly.Output, Path.Combine(assembly.Folder, VideoFolders.ThumbnailFile), cancellationToken)
            .ConfigureAwait(false);
    }
}
