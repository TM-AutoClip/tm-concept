using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.References;

/// <summary>
/// What a measured reference video means for a template and for a video's plan (S1, 0.1.52; a DI service since S6 of the code layout report,
/// B16: the tempos come from <see cref="ITempoCatalog"/>).
/// </summary>
public interface IReferenceTempoMapper
{
    /// <summary>The template's tempo, the plan's targets, the transition energy and a palette suggestion of <paramref name="profile"/>.</summary>
    ReferenceSuggestion Suggest(ReferenceTempoProfile profile);

    /// <summary>The narration tempo whose changes every 10 seconds are nearest to <paramref name="cutsPer10Seconds"/> (log scale).</summary>
    NarrationTempo NearestTempo(double cutsPer10Seconds);

    /// <summary>The plan's targets of <paramref name="profile"/> for a video at <paramref name="tempo"/>.</summary>
    TempoTarget Target(ReferenceTempoProfile profile, ITempoProfile tempo);

    /// <summary>
    /// The plan's targets of a video's reference (null without one): the reference's numbers at the tempo in effect (the eases follow the
    /// tempo, the numbers follow the reference).
    /// </summary>
    TempoTarget? Target(ITempoSettings? style);

    /// <summary>The GSAP ease of a camera move of <paramref name="shape"/> at <paramref name="tempo"/> (one of <see cref="Plans.PlanEases.All"/>).</summary>
    string Ease(EaseShape shape, ITempoProfile tempo);

    /// <summary>A palette from the reference's most colourful main colour (a grey film: its first colour); null without colours.</summary>
    VideoPalette? Palette(ReferenceTempoProfile profile);

    /// <summary>
    /// The emphasis moments of the plan request (S1): each peak of the reference as the scene that plays at the same share of this video, once
    /// per scene. <paramref name="sceneSeconds"/> are the scenes' lengths in order; empty without peaks.
    /// </summary>
    IReadOnlyList<(int Scene, double Share)> Moments(ReferenceTempoProfile? profile, IReadOnlyList<double> sceneSeconds);

    /// <summary>The one line of the plan request about the reference (empty without one): its targets and its emphasis moments.</summary>
    string PlanText(ITempoSettings? style, IReadOnlyList<double> sceneSeconds);
}
