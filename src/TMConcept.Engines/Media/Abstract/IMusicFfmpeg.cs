using TMConcept.Core.Music;

namespace TMConcept.Engines.Media;

/// <summary>
/// One ffmpeg run of a music step (music 5: the join, the level and the cleaning shared this code in three copies): a missing ffmpeg or a run
/// that fails is written to the log and thrown as a <see cref="MusicGenerationException"/> with the step's own words (rule 17: a named
/// failure, never a stray exception).
/// </summary>
public interface IMusicFfmpeg
{
    /// <summary>
    /// Runs ffmpeg like <see cref="IFfmpeg.RunAsync"/>; on a failure the log says "ffmpeg could not <paramref name="task"/>" and the exception
    /// "<paramref name="failure"/> (ffmpeg N)." with <paramref name="code"/>.
    /// </summary>
    Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, string folder, string? output, Action<string>? line, string task, string failure,
        MusicFailure code, CancellationToken cancellationToken);
}
