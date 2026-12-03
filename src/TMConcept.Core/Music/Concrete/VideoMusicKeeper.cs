using Microsoft.Extensions.Logging;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IVideoMusicKeeper" />
public sealed class VideoMusicKeeper(IMyMusic collection, ILogger<VideoMusicKeeper> logger) : IVideoMusicKeeper
{
    /// <inheritdoc />
    public async Task<MyMusicEntry?> KeepAsync(GeneratedPiece piece, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(piece);
        var named = piece.Title.Trim().Length > 0 ? piece : piece with { Title = TitleOf(piece.VideoTitle, piece.Theme) };
        try
        {
            var entry = await collection.AddGeneratedAsync(named, cancellationToken).ConfigureAwait(false);
            logger.LogInformation("The video's music was kept in My music as {Title}", entry.Track.Title);
            return entry;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            // Not a reason to stop the video: it plays its own copy; only the collection misses the piece (said on screen, not silently).
            logger.LogWarning(Activity.LogEvents.OnScreen, ex, "The video's music could not be kept in My music; the video uses its own copy");
            return null;
        }
    }

    /// <inheritdoc />
    public string TitleOf(string videoTitle, string theme)
    {
        ArgumentNullException.ThrowIfNull(videoTitle);
        ArgumentNullException.ThrowIfNull(theme);
        var parts = new[] { Short(videoTitle, MusicGenerationRules.VideoTitleCharacters), Short(theme, MusicGenerationRules.ThemeCharacters) }
            .Where(p => p.Length > 0);
        return string.Join(MusicGenerationRules.TitleSeparator, parts);
    }

    // One line, cut at the last word that fits (a single long word is cut where it must), "…" when anything was cut.
    private static string Short(string text, int max)
    {
        var line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (line.Length <= max)
        {
            return line;
        }

        var space = line.LastIndexOf(' ', max - 1);
        return (space > 0 ? line[..space] : line[..(max - 1)]).TrimEnd(' ', ',', ';', '.', '-') + "…";
    }
}
