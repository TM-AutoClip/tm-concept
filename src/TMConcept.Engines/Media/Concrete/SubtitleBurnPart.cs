using TMConcept.Core.Media;

namespace TMConcept.Engines.Media;

/// <summary>
/// The ASS file burned in first (libass, with <see cref="MuxOverlay.FontsFolder"/> as its font folder): on-screen subtitles and what the
/// template draws (progress bar, closing card) with the template's fonts.
/// </summary>
public sealed class SubtitleBurnPart : IMuxFilterPart
{
    /// <inheritdoc />
    public int Order => 200;

    /// <inheritdoc />
    public void Add(MuxRequest request, FfmpegFilterGraph graph)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(graph);
        var overlay = request.Overlay;
        if (overlay.AssFile is not null)
        {
            graph.AddVideoFilter("ass=" + overlay.AssFile + (overlay.FontsFolder is null ? string.Empty : ":fontsdir=" + overlay.FontsFolder));
        }
    }
}
