using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>The quality check of the rendered video.</summary>
public sealed class QualityStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Quality;

    /// <inheritdoc />
    public override string TitleKey => "video.step.quality";
}
