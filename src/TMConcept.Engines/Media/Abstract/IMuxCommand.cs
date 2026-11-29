using TMConcept.Core.Media;

namespace TMConcept.Engines.Media;

/// <summary>The mux's ffmpeg arguments (pure: tests read them; <see cref="FfmpegMedia"/> runs them).</summary>
public interface IMuxCommand
{
    /// <summary>The whole ffmpeg argument list of <paramref name="request"/>.</summary>
    IReadOnlyList<string> Arguments(MuxRequest request);
}
