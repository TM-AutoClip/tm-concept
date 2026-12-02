namespace TMConcept.Engines.Media;

/// <summary>How an ffmpeg run ended (<see cref="IFfmpeg"/>).</summary>
/// <param name="ExitCode">The exit code.</param>
/// <param name="LastLines">The last output lines (they can name the user's folders: <see cref="Error"/> masks them).</param>
/// <param name="Ok">It ended with 0 and wrote the output it was asked for.</param>
public sealed record FfmpegResult(int ExitCode, string LastLines, bool Ok) : IFfmpegResult
{
    /// <summary>
    /// The last lines for the log, each of <paramref name="masks"/> (a path and what stands for it) replaced first and the text cut after
    /// (<see cref="Core.Processes.ChildOutput.Summary(string, int, int)"/>), so a cut never leaves part of a path.
    /// </summary>
    public string Error(params (string Path, string Mask)[] masks)
    {
        ArgumentNullException.ThrowIfNull(masks);
        var text = LastLines;
        foreach (var (path, mask) in masks)
        {
            text = text.Replace(path, mask, StringComparison.Ordinal);
        }

        return Core.Processes.ChildOutput.Summary(text).Trim();
    }
}
