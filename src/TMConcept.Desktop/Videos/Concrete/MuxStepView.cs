using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>ffmpeg joins the video, the narration and the subtitles.</summary>
public sealed class MuxStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Mux;

    /// <inheritdoc />
    public override string TitleKey => "video.step.mux";
}
