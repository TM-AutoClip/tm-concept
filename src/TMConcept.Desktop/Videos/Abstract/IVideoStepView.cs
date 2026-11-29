using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// How one step of a video run is drawn in its stage list (S5 of the code layout report, B19, 29 Nov 2026: before, the progress view model
/// asked "is this the code step / the render / the narration?" with ifs on the step's name). The descriptors come from DI, one per
/// <see cref="VideoStepKind"/>; the rows are shown in the order of the work.
/// </summary>
public interface IVideoStepView
{
    /// <summary>The step this row shows.</summary>
    VideoStepKind Step { get; }

    /// <summary>The step's name on the screen (its text key).</summary>
    string TitleKey { get; }

    /// <summary>The text key of the running step's count ("3/8 scenes" for the narration, "3/8" otherwise).</summary>
    string CountKey { get; }

    /// <summary>The model call's own line (sent, thinking, writing with about how many tokens) is shown under this row and stays when it ends.</summary>
    bool ShowsCall { get; }

    /// <summary>The engine's line under this row is cleared when the step ends (the render's frame counter means nothing afterwards).</summary>
    bool ClearsDetail { get; }
}
