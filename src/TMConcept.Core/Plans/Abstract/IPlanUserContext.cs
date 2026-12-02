using TMConcept.Core.Styles;

namespace TMConcept.Core.Plans;

/// <summary>What the parts of the plan prompt's user text are written for (<see cref="PlanUserContext"/>).</summary>
public interface IPlanUserContext
{
    /// <summary>The video's title.</summary>
    string Title { get; }

    /// <summary>The video's language code.</summary>
    string Language { get; }

    /// <summary>The video's settings (its look, tempo and reference); null for none.</summary>
    IVideoSettings? Style { get; }

    /// <summary>The look the video is drawn in, Auto resolved.</summary>
    EffectiveLook Look { get; }

    /// <summary>The scenes of this call.</summary>
    IReadOnlyList<PlanScene> Scenes { get; }

    /// <summary>The part of a long video this call plans; null for a video planned in one call.</summary>
    PlanPart? Part { get; }
}
