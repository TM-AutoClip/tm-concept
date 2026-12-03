using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Music;

namespace TMConcept.Engines.Media;

/// <summary>
/// The pieces of one length joined with the app's ffmpeg (music 1, <see cref="IMusicJoiner"/>): every piece at 48 kHz stereo (a model's mono
/// or 16 kHz piece is made alike), each joined to the next with a triangular <c>acrossfade</c> (as the bed's loop copies), cut at the asked
/// length with a short fade at its end, written as FLAC.
/// </summary>
public sealed class FfmpegMusicJoiner(IFfmpeg ffmpeg, ILogger<FfmpegMusicJoiner> logger) : IMusicJoiner
{
    /// <summary>The ffmpeg arguments that join <paramref name="files"/> into <paramref name="output"/> (pure; tests read them).</summary>
    public static IReadOnlyList<string> Arguments(IReadOnlyList<string> files, double crossfadeSeconds, int seconds, double endFadeSeconds, string output)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count < 2)
        {
            throw new ArgumentException("Joining needs at least two pieces.", nameof(files));
        }

        var c = CultureInfo.InvariantCulture;
        var arguments = new List<string> { "-hide_banner", "-loglevel", "error", "-y" };
        var filter = new StringBuilder();
        for (var i = 0; i < files.Count; i++)
        {
            arguments.Add("-i");
            arguments.Add(files[i]);
            filter.Append(c, $"[{i}:a]aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo[p{i}];");
        }

        var previous = "p0";
        for (var i = 1; i < files.Count; i++)
        {
            var next = "j" + i.ToString(c);
            filter.Append(c, $"[{previous}][p{i}]acrossfade=d={crossfadeSeconds:0.###}:c1=tri:c2=tri[{next}];");
            previous = next;
        }

        var fade = Math.Min(endFadeSeconds, seconds / 4.0);
        filter.Append(c, $"[{previous}]atrim=duration={seconds},afade=t=out:st={seconds - fade:0.###}:d={fade:0.###}[out]");
        arguments.AddRange(["-filter_complex", filter.ToString(), "-map", "[out]", "-c:a", "flac", output]);
        return arguments;
    }

    /// <inheritdoc />
    public async Task JoinAsync(IReadOnlyList<string> files, double crossfadeSeconds, int seconds, string output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(files);
        var folder = Path.GetDirectoryName(Path.GetFullPath(output))!;
        Directory.CreateDirectory(folder);
        FfmpegResult result;
        try
        {
            result = await ffmpeg.RunAsync(Arguments(files, crossfadeSeconds, seconds, MusicGenerationRules.EndFadeSeconds, output), folder, output, null,
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // Rule 17: ffmpeg missing or not starting stops the piece with a named failure, never a stray exception.
            logger.LogWarning(ex, "ffmpeg could not be started to join the {Count} music pieces", files.Count);
            throw new MusicGenerationException("The music pieces could not be joined: " + ex.Message, ex) { Code = MusicFailure.Music };
        }

        if (!result.Ok)
        {
            logger.LogWarning("ffmpeg could not join the {Count} music pieces ({Code}): {Lines}", files.Count, result.ExitCode, result.Error((folder, "<work>")));
            throw new MusicGenerationException($"The {files.Count} music pieces could not be joined (ffmpeg {result.ExitCode}).") { Code = MusicFailure.Music };
        }
    }
}
