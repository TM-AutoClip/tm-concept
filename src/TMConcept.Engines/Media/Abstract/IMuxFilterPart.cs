using TMConcept.Core.Media;

namespace TMConcept.Engines.Media;

/// <summary>
/// One piece of the mux's ffmpeg command (S4 of the code layout report, B12): it reads its own part of the <see cref="MuxRequest"/> and adds
/// its inputs and filters to the <see cref="FfmpegFilterGraph"/>, which numbers the inputs and joins the chains. Parts come from DI; a new
/// layer (a sound effect, a cross-fade) is a new part.
/// </summary>
public interface IMuxFilterPart
{
    /// <summary>
    /// The parts run in this order (lowest first). It is the order of the inputs (narration, photo, music) and, inside the picture, the order
    /// the filters are applied in (subtitles, then the photo over them, then the fades darken everything).
    /// </summary>
    int Order { get; }

    /// <summary>Adds this part's inputs and filters (nothing when the request has none of it).</summary>
    void Add(MuxRequest request, FfmpegFilterGraph graph);
}
