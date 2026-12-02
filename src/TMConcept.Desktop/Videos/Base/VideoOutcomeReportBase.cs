using TMConcept.Core.Activity;
using TMConcept.Core.Notifications;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// The lines of a video's outcome (<see cref="IVideoOutcomeReport"/>): every failure is one red "video.failed" line with the title (the log
/// file gets the placeholder) and one notification with the same words; a subclass reports made videos, the pipeline's failures and the end of a run.
/// </summary>
public abstract class VideoOutcomeReportBase(IActivityLog activity, INotifier notifier, IAppText text) : IVideoOutcomeReport
{
    /// <summary>The activity panel.</summary>
    protected IActivityLog Activity => activity;

    /// <summary>The notifications.</summary>
    protected INotifier Notifier => notifier;

    /// <summary>The app's texts.</summary>
    protected IAppText Text => text;

    /// <inheritdoc />
    public abstract string Made(VideoRecord record);

    /// <inheritdoc />
    public abstract string Failed(string title, VideoException failure);

    /// <inheritdoc />
    public void FailedBeforeStart(string title, string error) => Notify(FailureLine(title, error, 0));

    /// <inheritdoc />
    public void Canceled(string title) =>
        activity.Add(ActivityLevel.Warning, text.Format("video.canceled.log", title), text.Format("video.canceled.log", ActivityPlaceholders.Title));

    /// <inheritdoc />
    public void Crashed(string title, Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        Notify(FailureLine(title, error.Message, 0));
    }

    /// <inheritdoc />
    public abstract string? Ended(QueueRunResult result);

    /// <summary>The red line of a failure in the activity panel; its text (the notification's first line).</summary>
    protected string FailureLine(string title, string reason, decimal spentUsd)
    {
        var line = text.Format("video.failed", title, reason, text.Usd(spentUsd));
        activity.Add(ActivityLevel.Error, line, text.Format("video.failed", ActivityPlaceholders.Title, reason, text.Usd(spentUsd)));
        return line;
    }

    /// <summary>The notification of a failure: its red line, then <paramref name="noted"/> (the warnings gathered before it).</summary>
    protected void Notify(string line, IEnumerable<string>? noted = null) =>
        notifier.Notify(new AppNotification(NotificationKind.Failed, text["video.failed.title"], string.Join('\n', (noted ?? []).Prepend(line))));
}
