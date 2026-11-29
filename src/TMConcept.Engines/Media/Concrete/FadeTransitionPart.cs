using System.Globalization;
using TMConcept.Core.Media;

namespace TMConcept.Engines.Media;

/// <summary>
/// The fade through black at the start of every scene with a soft transition: the picture (subtitles and photo too) goes dark over
/// <see cref="Core.Scenes.SceneTransitions.FadeHalfMs"/> before the scene's start and comes back over the same time after it, whatever the
/// video code drew; the timing does not change.
/// </summary>
public sealed class FadeTransitionPart : IMuxFilterPart
{
    /// <inheritdoc />
    public int Order => 400;

    /// <inheritdoc />
    public void Add(MuxRequest request, FfmpegFilterGraph graph)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(graph);
        foreach (var filter in Filters(request.FadesMs))
        {
            graph.AddVideoFilter(filter);
        }
    }

    /// <summary>
    /// Two fades per soft transition, each only inside its own part (<c>enable</c>): out to black just before the scene's start, in from black
    /// just after it; outside them the picture passes unchanged (a plain fade out would leave everything after it black). Times in invariant
    /// seconds; a transition at the very start is skipped.
    /// </summary>
    public IReadOnlyList<string> Filters(IReadOnlyList<long> fadesMs)
    {
        ArgumentNullException.ThrowIfNull(fadesMs);
        var c = CultureInfo.InvariantCulture;
        var half = Core.Scenes.SceneTransitions.FadeHalfMs / 1000.0;
        var filters = new List<string>();
        foreach (var at in fadesMs.Where(f => f > 0).Distinct().Order())
        {
            var start = at / 1000.0;
            var before = Math.Max(0, start - half);
            filters.Add(string.Create(c, $"fade=t=out:st={before:0.###}:d={start - before:0.###}:enable='between(t,{before:0.###},{start:0.###})'"));
            filters.Add(string.Create(c, $"fade=t=in:st={start:0.###}:d={half:0.###}:enable='between(t,{start:0.###},{start + half:0.###})'"));
        }

        return filters;
    }
}
