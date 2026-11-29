using System.Globalization;
using TMConcept.Core.Media;

namespace TMConcept.Engines.Media;

/// <summary>
/// The round channel photo over the closing card: an input of its own, looped only for its own seconds and shifted to its start (so the circle
/// is computed only for those frames), cut to a circle and laid over the picture with the subtitles burned in.
/// </summary>
public sealed class PhotoOverlayPart : IMuxFilterPart
{
    /// <inheritdoc />
    public int Order => 300;

    /// <inheritdoc />
    public void Add(MuxRequest request, FfmpegFilterGraph graph)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(graph);
        if (request.Overlay.Photo is not { } photo)
        {
            return;
        }

        var c = CultureInfo.InvariantCulture;
        var seconds = Math.Max(0.1, photo.EndSeconds - photo.StartSeconds);
        var input = graph.AddInput(["-loop", "1", "-framerate", photo.Fps.ToString(c), "-t", seconds.ToString("0.###", c)], photo.File);
        var size = photo.Size.ToString(c);
        var start = photo.StartSeconds.ToString("0.###", c);
        var side = string.Create(c, $"[{input}:v]scale={size}:{size}:force_original_aspect_ratio=increase,crop={size}:{size},format=rgba,")
            + "geq=r='r(X,Y)':g='g(X,Y)':b='b(X,Y)':a='if(lte(hypot(X-W/2,Y-H/2),W/2),255,0)',"
            + string.Create(c, $"fade=t=in:st=0:d={photo.FadeSeconds.ToString("0.###", c)}:alpha=1,setpts=PTS+{start}/TB");
        graph.AddOverlay(side, "photo", string.Create(c, $"overlay=x={photo.X}:y={photo.Y}:eof_action=pass:enable='gte(t,{start})'"));
    }
}
