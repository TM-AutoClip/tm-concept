using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>Narration, scene by scene: its count names the scenes ("3/8 scenes").</summary>
public sealed class SpeechStepView : VideoStepViewBase
{
    /// <inheritdoc />
    public override VideoStepKind Step => VideoStepKind.Speech;

    /// <inheritdoc />
    public override string TitleKey => "video.step.speech";

    /// <inheritdoc />
    public override string CountKey => "video.stage.scenes";
}
