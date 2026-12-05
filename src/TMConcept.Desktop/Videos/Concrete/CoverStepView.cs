using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>The cover after the saved video (plan 0.1.93).</summary>
public sealed class CoverStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Cover;

    /// <inheritdoc />
    public override string TitleKey => "video.step.cover";
}
