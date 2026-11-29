using Microsoft.Extensions.Logging;
using TMConcept.Core.Processes;
using TMConcept.Core.Tools;

namespace TMConcept.Engines.Media;

/// <summary><see cref="IFfmpeg"/> with the app's ffmpeg (<see cref="IToolLocator"/>) and the process runner.</summary>
public sealed class FfmpegRunner(IToolLocator tools, IProcessRunner runner, ILogger<FfmpegRunner> logger) : IFfmpeg
{
    /// <inheritdoc />
    public async Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, string folder, string? output, Action<string>? line,
        CancellationToken cancellationToken)
    {
        var ffmpeg = tools.Require(ToolKind.Ffmpeg);
        var result = await runner.RunAsync(new ProcessStart(ffmpeg, arguments, folder), line, cancellationToken).ConfigureAwait(false);
        return new FfmpegResult(result.ExitCode, result.LastLines, result.ExitCode == 0 && (output is null || File.Exists(output)));
    }

    /// <inheritdoc />
    public async Task RunOrThrowAsync(IReadOnlyList<string> arguments, string folder, string output, string task, CancellationToken cancellationToken)
    {
        var result = await RunAsync(arguments, folder, output, null, cancellationToken).ConfigureAwait(false);
        if (!result.Ok)
        {
            // Not trimmed, as the mux wrote it before (0.1.44): the message reaches the video's error line.
            var lines = ChildOutput.Summary(result.LastLines);
            logger.LogError("ffmpeg {Task} failed ({Code}): {Lines}", task, result.ExitCode, lines);
            throw new InvalidOperationException($"ffmpeg failed ({result.ExitCode}): {lines}");
        }
    }

    /// <inheritdoc />
    public async Task<FfmpegResult> ProbeAsync(IReadOnlyList<string> arguments, string folder, Action<string>? line, CancellationToken cancellationToken)
    {
        var ffprobe = tools.Sibling(ToolKind.Ffmpeg, "ffprobe");
        var result = await runner.RunAsync(new ProcessStart(ffprobe, arguments, folder), line, cancellationToken).ConfigureAwait(false);
        return new FfmpegResult(result.ExitCode, result.LastLines, result.ExitCode == 0);
    }
}
