using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Music;

namespace TMConcept.Engines.Media;

/// <inheritdoc cref="IMusicFfmpeg" />
public sealed class MusicFfmpeg(IFfmpeg ffmpeg, ILogger<MusicFfmpeg> logger) : IMusicFfmpeg
{
    /// <inheritdoc />
    public async Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, string folder, string? output, Action<string>? line, string task, string failure,
        MusicFailure code, CancellationToken cancellationToken)
    {
        FfmpegResult result;
        try
        {
            result = await ffmpeg.RunAsync(arguments, folder, output, line, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            // Rule 17: ffmpeg missing or not starting stops the step with a named failure, never a stray exception.
            logger.LogWarning(ex, "ffmpeg could not be started to {Task}", task);
            throw new MusicGenerationException(failure + ": " + ex.Message, ex) { Code = code };
        }

        if (!result.Ok)
        {
            logger.LogWarning("ffmpeg could not {Task} ({Code}): {Lines}", task, result.ExitCode, result.Error((folder, "<work>")));
            throw new MusicGenerationException(string.Create(CultureInfo.InvariantCulture, $"{failure} (ffmpeg {result.ExitCode}).")) { Code = code };
        }

        return result;
    }
}
