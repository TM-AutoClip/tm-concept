using System.Globalization;
using TMConcept.Core.Media;

namespace TMConcept.Engines.Media;

/// <summary>The narration clips: one input each, resampled to 48 kHz and delayed to its scene's start; they always go through the mix.</summary>
public sealed class NarrationMixPart : IMuxFilterPart
{
    /// <inheritdoc />
    public int Order => 100;

    /// <inheritdoc />
    public void Add(MuxRequest request, FfmpegFilterGraph graph)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(graph);
        var c = CultureInfo.InvariantCulture;
        for (var i = 0; i < request.Narration.Count; i++)
        {
            var clip = request.Narration[i];
            var input = graph.AddInput([], clip.File);
            var delay = Math.Max(0, clip.StartMs).ToString(c);
            graph.AddAudio(new FfmpegAudioStream(string.Create(c, $"[{input}:a]aresample=48000,adelay={delay}|{delay}"), "a" + i.ToString(c), AlwaysMixed: true));
        }
    }
}
