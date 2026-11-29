using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>Scene images (their prompts first).</summary>
public sealed class ImagesStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Images;

    /// <inheritdoc />
    public override string TitleKey => "video.step.images";
}
