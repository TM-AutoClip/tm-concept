using TMConcept.Core.Models;
using TMConcept.Core.Speech;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="PlanContext"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanContext
{
    /// <summary>See <see cref="PlanContext.Spans"/>.</summary>
    IReadOnlyList<IReadOnlyList<SpeechSpan>?> Spans { get; }

    /// <summary>See <see cref="PlanContext.ImagePrompts"/>.</summary>
    IReadOnlyList<string> ImagePrompts { get; }

    /// <summary>See <see cref="PlanContext.PointsModel"/>.</summary>
    ResolvedModel? PointsModel { get; }

    /// <summary>A library music the concept chooses (0.1.45, <see cref="PreparedMusic.Automatic"/>): the plan call writes each scene's music hint and the track is chosen and laid under the scenes before the render (<see cref="RenderOutcome.Music"/>); null otherwise.</summary>
    PreparedMusic? Music { get; }

    /// <summary>The narration clips of the scenes (their silence after the last word may be cut to meet a beat); empty = none known.</summary>
    IReadOnlyList<Speech.SpeechClip?> Clips { get; }

    /// <summary>F10 (0.1.49): the scenes have their plans already (made and approved before the images, <see cref="VideoAssembler.DraftPlanAsync"/>): no plan call, only the image points are placed.</summary>
    bool Planned { get; }

    /// <summary>The profile's content kind id (0.1.72; empty = taken from the channel content): the plan prompt's kind part.</summary>
    string ContentKind { get; }

    /// <summary>The profile's target length in seconds (review of release 4): the plan's length comes from it like the concept's, never from the measured narration; 0 = not known.</summary>
    int TargetSeconds { get; }
}
