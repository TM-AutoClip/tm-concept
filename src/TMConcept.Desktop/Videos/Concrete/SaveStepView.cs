using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>The version folder, the thumbnail and the record.</summary>
public sealed class SaveStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Save;

    /// <inheritdoc />
    public override string TitleKey => "video.step.save";
}
