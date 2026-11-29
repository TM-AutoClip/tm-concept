using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// A step's row as most steps draw it: the title <c>video.step.&lt;step&gt;</c>, a plain "3/8" count, the engine's line kept under the row,
/// no model call line. A step that draws differently overrides only that.
/// </summary>
public abstract class VideoStepViewBase : IVideoStepView
{
    /// <inheritdoc />
    public abstract VideoStepKind Step { get; }

    /// <inheritdoc />
    public abstract string TitleKey { get; }

    /// <inheritdoc />
    public virtual string CountKey => "video.stage.count";

    /// <inheritdoc />
    public virtual bool ShowsCall => false;

    /// <inheritdoc />
    public virtual bool ClearsDetail => false;
}
