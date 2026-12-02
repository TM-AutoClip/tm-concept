namespace TMConcept.Desktop.Videos;

/// <summary>
/// Whether the user's own music file of the video page's checklist is there and readable (0.1.82, B5): ffprobe runs once per file and
/// change (path, last write time and size are remembered); the window never waits on the disk.
/// </summary>
public interface IMusicFileCheck
{
    /// <summary>
    /// Whether <paramref name="file"/> exists, and whether ffprobe reads a length from it (null when it could not be checked now, such as
    /// before ffmpeg is installed; that answer is not remembered).
    /// </summary>
    Task<(bool Exists, bool? Readable)> CheckAsync(string file, CancellationToken cancellationToken);
}
