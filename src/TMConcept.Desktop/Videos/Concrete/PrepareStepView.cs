using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>Scenes read, the work folder made, the models made ready.</summary>
public sealed class PrepareStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Prepare;

    /// <inheritdoc />
    public override string TitleKey => "video.step.prepare";
}
