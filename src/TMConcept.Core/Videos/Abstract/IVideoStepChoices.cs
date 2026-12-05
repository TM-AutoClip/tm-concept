using TMConcept.Core.Models;

namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VideoStepChoices"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoStepChoices
{
    /// <summary>See <see cref="VideoStepChoices.Speech"/>.</summary>
    StepModelChoice? Speech { get; }

    /// <summary>See <see cref="VideoStepChoices.Images"/>.</summary>
    StepModelChoice? Images { get; }

    /// <summary>See <see cref="VideoStepChoices.Reviewer"/>.</summary>
    StepModelChoice? Reviewer { get; }

    /// <summary>A voice is chosen: the video is narrated.</summary>
    bool SpeechOn { get; }

    /// <summary>An image model is chosen: the scenes get pictures.</summary>
    bool ImagesOn { get; }

    /// <summary>A reviewer is chosen and the template reviews: the rendered video is checked.</summary>
    bool QualityOn { get; }

    /// <summary>See <see cref="VideoStepChoices.CoverText"/>.</summary>
    StepModelChoice? CoverText { get; }

    /// <summary>See <see cref="VideoStepChoices.CoverImage"/>.</summary>
    StepModelChoice? CoverImage { get; }

    /// <summary>See <see cref="VideoStepChoices.CoverOn"/>.</summary>
    bool CoverOn { get; }
}
