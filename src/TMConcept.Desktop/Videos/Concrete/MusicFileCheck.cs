using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Media;

namespace TMConcept.Desktop.Videos;

/// <summary><see cref="IMusicFileCheck"/>: the answers of ffprobe by path, last write time and size (a changed file is read again).</summary>
public sealed class MusicFileCheck(IMediaTools media, ILogger<MusicFileCheck> logger) : IMusicFileCheck
{
    private readonly ConcurrentDictionary<(string Path, DateTime Written, long Size), bool> _known = new();

    /// <inheritdoc />
    public async Task<(bool Exists, bool? Readable)> CheckAsync(string file, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);
        var info = await Task.Run(() =>
        {
            var found = new FileInfo(file);
            return found.Exists ? (found.FullName, found.LastWriteTimeUtc, found.Length) : ((string, DateTime, long)?)null;
        }, cancellationToken).ConfigureAwait(true);
        if (info is not { } key)
        {
            return (false, null);
        }

        if (_known.TryGetValue(key, out var readable))
        {
            return (true, readable);
        }

        try
        {
            readable = await media.AudioDurationAsync(file, cancellationToken).ConfigureAwait(true) is not null;
            _known[key] = readable;
            return (true, readable);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // ffmpeg is not installed yet: the file is read when the video starts (as before).
            logger.LogInformation("The template's music file could not be checked now ({Error})", ex.Message);
            return (true, null);
        }
    }
}
