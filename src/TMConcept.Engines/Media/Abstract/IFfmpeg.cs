namespace TMConcept.Engines.Media;

/// <summary>
/// Runs the app's ffmpeg and ffprobe (S4 of the code layout report, B13): finding the tool, starting it in a folder and reading whether it
/// wrote its output were copied into every ffmpeg class before. A missing tool throws <see cref="Core.Tools.ToolInstallException"/> as
/// <see cref="Core.Tools.IToolLocator.Require"/> does.
/// </summary>
public interface IFfmpeg
{
    /// <summary>
    /// Runs ffmpeg with <paramref name="arguments"/> in <paramref name="folder"/>; the result is <see cref="FfmpegResult.Ok"/> when it ended
    /// with 0 and wrote <paramref name="output"/> (no output to check when <c>null</c>). Every output line goes to <paramref name="line"/>.
    /// </summary>
    Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, string folder, string? output, Action<string>? line, CancellationToken cancellationToken);

    /// <summary>
    /// Runs ffmpeg like <see cref="RunAsync"/>; when it fails the error is logged ("ffmpeg <paramref name="task"/> failed") and an
    /// <see cref="InvalidOperationException"/> "ffmpeg failed (code): last lines" is thrown (the callers turn it into their own error).
    /// </summary>
    Task RunOrThrowAsync(IReadOnlyList<string> arguments, string folder, string output, string task, CancellationToken cancellationToken);

    /// <summary>Runs ffprobe (next to ffmpeg) with <paramref name="arguments"/> in <paramref name="folder"/>.</summary>
    Task<FfmpegResult> ProbeAsync(IReadOnlyList<string> arguments, string folder, Action<string>? line, CancellationToken cancellationToken);
}
