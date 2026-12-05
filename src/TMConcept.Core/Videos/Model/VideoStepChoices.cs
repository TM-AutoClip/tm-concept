using TMConcept.Core.Models;

namespace TMConcept.Core.Videos;

/// <summary>
/// The profile's model choices a video run reads before anything starts (its choices on the video page): the narration, the image and the
/// quality check step. Off = no voice / no image call / no review at all; null when the run does not read the step (narration switched off
/// for the video, images not made by a model, a template whose quality mode does not review). The run's plan (which steps it shows) follows
/// from them (<see cref="IVideoStep.Rows"/>). Plan 0.1.93: the cover's text and image models (null or off = no cover).
/// </summary>
public sealed record VideoStepChoices(StepModelChoice? Speech, StepModelChoice? Images, StepModelChoice? Reviewer) : IVideoStepChoices
{
    /// <summary>The cover text model of the video's direction (plan 0.1.93; null = none chosen).</summary>
    public StepModelChoice? CoverText { get; init; }

    /// <summary>The cover image model of the video's direction (plan 0.1.93; null = none chosen).</summary>
    public StepModelChoice? CoverImage { get; init; }

    /// <summary>A cover text model and a cover image model are both chosen: the video gets a cover after it is saved.</summary>
    public bool CoverOn => !StepModelResolver.IsOff(CoverText) && !StepModelResolver.IsOff(CoverImage);

    /// <summary>A voice is chosen: the video is narrated.</summary>
    public bool SpeechOn => !StepModelResolver.IsOff(Speech);

    /// <summary>An image model is chosen: the scenes get pictures.</summary>
    public bool ImagesOn => !StepModelResolver.IsOff(Images);

    /// <summary>A reviewer is chosen and the template reviews: the rendered video is checked.</summary>
    public bool QualityOn => !StepModelResolver.IsOff(Reviewer);
}
