using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>The scenes timed to their clips; the music model's line while it makes the video's music.</summary>
public sealed class TimingStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Timing;

    /// <inheritdoc />
    public override string TitleKey => "video.step.timing";
}
