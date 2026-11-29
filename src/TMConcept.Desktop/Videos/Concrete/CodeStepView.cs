using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>The video code call: the model's own line under the row (it stays when the answer is received).</summary>
public sealed class CodeStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Code;

    /// <inheritdoc />
    public override string TitleKey => "video.step.code";

    /// <inheritdoc />
    public override bool ShowsCall => true;
}
