using TMConcept.Core.Videos;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// How the video page tells what happened to a video and to a run of the queue (0.1.88, big classes 1: was the page's own code): lines in the
/// activity panel (and the log file), notifications, and the line the page shows. A title shown on screen goes to the log file as a
/// placeholder (profile and concept names may be personal).
/// </summary>
public interface IVideoOutcomeReport
{
    /// <summary>A made video: one notification with the cost and its problems, every line in the activity panel; the page's last line.</summary>
    string Made(VideoRecord record);

    /// <summary>A video the pipeline failed: the reason, what it paid, the warnings gathered before; the page's last line.</summary>
    string Failed(string title, VideoException failure);

    /// <summary>A video that failed before it started (its profile is gone, its model has no key): a red line and a notification.</summary>
    void FailedBeforeStart(string title, string error);

    /// <summary>A video that was cancelled: a yellow line.</summary>
    void Canceled(string title);

    /// <summary>Any other error of a video (a file gone, the graphics card gone, a crash of a step): a red line and a notification.</summary>
    void Crashed(string title, Exception error);

    /// <summary>How a run of the queue ended: the page's status line (null when the run ran out of items or was cancelled: nothing more to say).</summary>
    string? Ended(QueueRunResult result);
}
