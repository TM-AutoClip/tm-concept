using Microsoft.Extensions.Logging;
using TMConcept.Core.Media;
using TMConcept.Core.Paths;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicFileCopier" />
public sealed class MusicFileCopier(IMediaTools media, ILogger<MusicFileCopier> logger, IFileCopier files) : IMusicFileCopier
{
    /// <inheritdoc />
    public async Task<PreparedMusic> CopyAsync(string? from, AssetEntry entry, string origin, string work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (string.IsNullOrWhiteSpace(from) || !File.Exists(from))
        {
            // The file name only: the folder is the user's.
            logger.LogError(Activity.LogEvents.OnScreen, "The music file {File} was not found; the video is stopped", Path.GetFileName(from ?? string.Empty));
            throw new VideoException("The music file was not found: " + Path.GetFileName(from ?? string.Empty)) { Code = "music" };
        }

        var folder = Path.Combine(work, VideoFolders.Music);
        Directory.CreateDirectory(folder);
        var name = LibraryPaths.SafeName(Path.GetFileNameWithoutExtension(from), "music") + Path.GetExtension(from).ToLowerInvariant();
        var copy = Path.Combine(folder, name);
        try
        {
            await files.CopyAsync(from, copy, FileMode.Create, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogError(Activity.LogEvents.OnScreen, ex, "The music file {File} could not be read; the video is stopped", Path.GetFileName(from));
            throw new VideoException("The music file could not be read: " + Path.GetFileName(from), ex) { Code = "music" };
        }

        var duration = await media.AudioDurationAsync(copy, cancellationToken).ConfigureAwait(false);
        if (duration is not > 0)
        {
            logger.LogError(Activity.LogEvents.OnScreen, "The music file {File} is damaged or has no sound; the video is stopped", Path.GetFileName(from));
            throw new VideoException("The music file is damaged or has no sound: " + Path.GetFileName(from)) { Code = "music" };
        }

        logger.LogInformation("Background music: {File} ({Seconds:0.0} s, {Origin})", name, duration.Value / 1000.0, origin);
        entry.File = name;
        return new PreparedMusic(copy, duration.Value, entry);
    }
}
