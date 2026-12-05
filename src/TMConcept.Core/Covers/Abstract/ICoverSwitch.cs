namespace TMConcept.Core.Covers;

/// <summary>
/// "Kapak da üret" (plan 0.1.94): whether the videos get a cover at all, one app-wide switch (<see cref="Settings.AppSettings.MakeCover"/>).
/// Read once when a video starts (<see cref="Videos.VideoPipeline"/>) and when the page makes the models ready, so a change while the queue
/// runs reaches the next video, never the one being made. On alone makes no cover: the video's direction also needs a cover text and a cover
/// image model (no default model).
/// </summary>
public interface ICoverSwitch
{
    /// <summary>The switch is on now.</summary>
    bool On { get; }
}
