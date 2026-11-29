using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>The engine renders: its frame line is cleared when the render ends.</summary>
public sealed class RenderStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Render;

    /// <inheritdoc />
    public override string TitleKey => "video.step.render";

    /// <inheritdoc />
    public override bool ClearsDetail => true;
}
