using TMConcept.Core.Concepts;
using TMConcept.Core.Costs;
using TMConcept.Core.Engines;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>The estimate of making videos (or a new version's code) before anything is paid for, with the models chosen on the page.</summary>
public interface IVideoCostEstimator
{
    /// <summary>
    /// The estimate of the given concepts; <paramref name="engine"/> null = the code prompt without the engine's own rules. With a template
    /// (<paramref name="style"/>) its prompt block is counted, its subtitles choice replaces <paramref name="subtitles"/>, a spoken closing adds
    /// its sentence to the narration and its drawing style goes into the image prompt. With both cover models (plan 0.1.94: "Kapak da üret" on)
    /// every video's cover is counted (<see cref="CoverCostLine"/>).
    /// </summary>
    CostEstimate Estimate(IReadOnlyList<Concept> concepts, Profile profile, IVideoEngine? engine, CatalogModel? code, CatalogModel? image,
        CatalogModel? speech, bool subtitles, Styles.IVideoSettings? style = null, CatalogModel? reviewer = null, CatalogModel? coverText = null,
        CatalogModel? coverImage = null);

    /// <summary>
    /// The quality mode's lines of the given concepts (F11 + F14, 0.1.50), one per cost label, added up over the concepts; empty in Fast mode or
    /// without a reviewer.
    /// </summary>
    IReadOnlyList<QualityCostLine> QualityLines(IReadOnlyList<Concept> concepts, Profile profile, IVideoEngine? engine, CatalogModel? code,
        CatalogModel? image, CatalogModel? reviewer, bool subtitles, Styles.IVideoSettings? style);

    /// <summary>The video code call for <paramref name="input"/> with its one repair (<see cref="IVideoCodeCost.Code"/>; a new version with another engine).</summary>
    CostEstimate Code(RenderInput input, string language, IVideoEngine? engine, CatalogModel code, bool subtitles, Styles.IVideoSettings? style = null);
}
