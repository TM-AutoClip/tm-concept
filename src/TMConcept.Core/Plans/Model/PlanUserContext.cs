using TMConcept.Core.Styles;

namespace TMConcept.Core.Plans;

/// <summary>What the parts of the plan prompt's user text are written for (code layout 2: the parts of <see cref="PlanPrompt.User"/> read it).</summary>
/// <param name="Title">The video's title.</param>
/// <param name="Language">The video's language code.</param>
/// <param name="Style">The video's settings; null for none.</param>
/// <param name="Look">The look the video is drawn in (<see cref="ILookResolver.Effective"/>).</param>
/// <param name="Scenes">The scenes of this call.</param>
/// <param name="Part">The part of a long video this call plans; null for a video planned in one call.</param>
public sealed record PlanUserContext(string Title, string Language, IVideoSettings? Style, EffectiveLook Look, IReadOnlyList<PlanScene> Scenes, PlanPart? Part)
    : IPlanUserContext;
