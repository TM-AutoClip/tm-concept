using TMConcept.Engines.Media;

namespace TMConcept.Tests.Fakes;

/// <summary>An ffmpeg whose every run ends as <paramref name="result"/> says (or throws); nothing runs (music 5: the music steps' failures).</summary>
internal sealed class ScriptedFfmpeg(Func<FfmpegResult> result) : IFfmpeg
{
    /// <inheritdoc />
    public Task<FfmpegResult> RunAsync(IReadOnlyList<string> arguments, string folder, string? output, Action<string>? line, CancellationToken cancellationToken) =>
        Task.FromResult(result());

    /// <inheritdoc />
    public Task RunOrThrowAsync(IReadOnlyList<string> arguments, string folder, string output, string task, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    /// <inheritdoc />
    public Task<FfmpegResult> ProbeAsync(IReadOnlyList<string> arguments, string folder, Action<string>? line, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
