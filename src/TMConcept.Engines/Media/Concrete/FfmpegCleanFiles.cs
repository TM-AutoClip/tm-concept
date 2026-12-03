using TMConcept.Core.Music;

namespace TMConcept.Engines.Media;

/// <summary>
/// <see cref="IMusicCleanFiles"/> with the app's ffmpeg (music 5): any piece as a 32-bit float WAV, the cleaned samples as 24-bit FLAC, and an
/// ffmpeg filter run straight into a 24-bit FLAC. A missing ffmpeg or a failed run is a named failure (rule 17).
/// </summary>
public sealed class FfmpegCleanFiles(IMusicFfmpeg ffmpeg) : IMusicCleanFiles
{
    /// <summary>The ffmpeg arguments that write <paramref name="input"/> as a float WAV (pure).</summary>
    public static IReadOnlyList<string> DecodeArguments(string input, string wav) =>
        ["-hide_banner", "-loglevel", "error", "-y", "-i", input, "-vn", "-map_metadata", "-1", "-c:a", "pcm_f32le", wav];

    /// <summary>The ffmpeg arguments that write <paramref name="input"/> through <paramref name="filter"/> (none: as it is) as a 24-bit FLAC (pure).</summary>
    public static IReadOnlyList<string> FlacArguments(string input, string? filter, string flac) =>
    [
        "-hide_banner", "-loglevel", "error", "-y", "-i", input, "-vn", "-map_metadata", "-1",
        .. filter is null ? Array.Empty<string>() : ["-af", filter],
        "-c:a", "flac", "-sample_fmt", "s32", flac,
    ];

    /// <inheritdoc />
    public Task DecodeAsync(string input, string wav, CancellationToken cancellationToken) =>
        RunAsync(DecodeArguments(input, wav), wav, "read", cancellationToken);

    /// <inheritdoc />
    public Task EncodeAsync(string wav, string flac, CancellationToken cancellationToken) =>
        RunAsync(FlacArguments(wav, null, flac), flac, "write", cancellationToken);

    /// <inheritdoc />
    public Task FilterAsync(string input, string filter, string flac, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(filter);
        return RunAsync(FlacArguments(input, filter, flac), flac, "clean", cancellationToken);
    }

    private async Task RunAsync(IReadOnlyList<string> arguments, string output, string step, CancellationToken cancellationToken)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(output))!;
        Directory.CreateDirectory(folder);
        await ffmpeg.RunAsync(arguments, folder, output, null, step + " a piece", "The piece could not be cleaned", MusicFailure.Cleaning, cancellationToken)
            .ConfigureAwait(false);
    }
}
