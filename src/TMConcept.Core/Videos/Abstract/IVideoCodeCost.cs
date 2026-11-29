using TMConcept.Core.Costs;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The video code call's estimate for a timed input (its real prompt): the first make's code line, the plan notes' extra call and a new
/// version with another engine read it.
/// </summary>
public interface IVideoCodeCost
{
    /// <summary>
    /// The video code call for <paramref name="input"/>: from <see cref="VideoCostEstimator.CodeOutputMin"/> output tokens to the call's whole
    /// budget, plus one repair at the high end. With a template (<paramref name="style"/>) the prompt is the one the video gets: its block
    /// counted, its subtitles choice used.
    /// </summary>
    CostEstimate Code(RenderInput input, string language, IVideoEngine? engine, CatalogModel code, bool subtitles, Styles.IVideoSettings? style = null);

    /// <summary>One code (or plan) call for <paramref name="input"/> without its repair: from the fewest output tokens to the whole budget.</summary>
    CostEstimate Call(RenderInput input, string language, IVideoEngine? engine, CatalogModel code, bool subtitles, Styles.IVideoSettings? style = null);
}
