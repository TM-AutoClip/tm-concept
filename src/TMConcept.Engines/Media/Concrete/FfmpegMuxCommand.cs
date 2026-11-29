using TMConcept.Core.Media;

namespace TMConcept.Engines.Media;

/// <summary>
/// <see cref="IMuxCommand"/>: the parts (<see cref="IMuxFilterPart"/>, from DI, in their order) fill one <see cref="FfmpegFilterGraph"/>; the
/// picture is encoded again only when something is drawn over it (copied otherwise), the sound is AAC. Without narration, music, subtitles and
/// fades the video is only copied. The app's own ffmpeg; processor only.
/// </summary>
public sealed class FfmpegMuxCommand(IEnumerable<IMuxFilterPart> parts) : IMuxCommand
{
    private readonly IReadOnlyList<IMuxFilterPart> _parts = [.. parts.OrderBy(p => p.Order)];

    /// <inheritdoc />
    public IReadOnlyList<string> Arguments(MuxRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var graph = new FfmpegFilterGraph(request.SilentVideo);
        foreach (var part in _parts)
        {
            part.Add(request, graph);
        }

        var arguments = new List<string> { "-hide_banner", "-loglevel", "error", "-y" };
        arguments.AddRange(graph.Inputs);
        if (graph.Filter() is { } filter)
        {
            arguments.AddRange(["-filter_complex", filter]);
        }

        arguments.AddRange(["-map", graph.Drawn ? "[v]" : "0:v"]);
        if (graph.HasAudio)
        {
            arguments.AddRange(["-map", "[a]", "-c:a", "aac", "-b:a", "192k"]);
        }

        // The encoder settings of every finished video since 0.1.0 (only when something is drawn; otherwise the engine's picture is copied).
        arguments.AddRange(graph.Drawn ? ["-c:v", "libx264", "-preset", "medium", "-crf", "20", "-pix_fmt", "yuv420p"] : ["-c:v", "copy"]);
        arguments.AddRange(["-movflags", "+faststart", request.Output]);
        return arguments;
    }
}
