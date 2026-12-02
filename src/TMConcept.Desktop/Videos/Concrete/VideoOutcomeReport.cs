using System.Globalization;
using TMConcept.Core.Activity;
using TMConcept.Core.Notifications;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Videos;

/// <inheritdoc cref="IVideoOutcomeReport" />
public sealed class VideoOutcomeReport(IActivityLog activity, INotifier notifier, IAppText text, IVideoFailureText failures)
    : VideoOutcomeReportBase(activity, notifier, text)
{
    /// <summary>
    /// The warnings of a video that the notification names (warning code, text key of a made video, log level, text key when the run failed
    /// later: "was made silent" would be wrong then).
    /// </summary>
    private static readonly (string Code, string Key, ActivityLevel Level, string NotedKey)[] Problems =
    [
        (VideoWarnings.SpeechOff, "video.silent.off", ActivityLevel.Warning, "video.noted.speech_off"),
        (VideoWarnings.SpeechSkipped, "video.speech.skipped", ActivityLevel.Warning, "video.noted.speech_skipped"),
        (VideoWarnings.FrameCheck, "video.frames.fallback", ActivityLevel.Warning, "video.noted.frame_check"),
        (VideoWarnings.FrameWeak, "video.frames.weak", ActivityLevel.Warning, "video.noted.frame_weak"),
        (VideoWarnings.NoThumbnail, "video.thumbnail.none", ActivityLevel.Warning, "video.noted.no_thumbnail"),

        // The motion check of the finished video (0.1.41): yellow, the video is kept; the times are in the log, the strips in checks/.
        .. VideoWarnings.Motion.Select(code => (code, "video." + code, ActivityLevel.Warning, "video.noted." + code)),

        // The subtitles' word times (0.1.48): a sentence heard poorly, or a part that kept estimated times; yellow, the video is kept.
        .. VideoWarnings.Subtitles.Select(code => (code, "video." + code, ActivityLevel.Warning, "video.noted." + code)),
    ];

    /// <summary>
    /// A made video: one notification with the cost and the problems of the video (silent, no images…; they are also badges and notes on the
    /// Produced videos page), every line in the log file; the page's last line ("Last: Theodosian walls · 0.38 $ · 6:12").
    /// </summary>
    public override string Made(VideoRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var warnings = record.Warnings.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var problems = new List<string>();
        foreach (var (code, key, level, _) in Problems)
        {
            if (warnings.Contains(code))
            {
                Activity.Add(level, Text.Format(key, record.Title), Text.Format(key, ActivityPlaceholders.Title));
                problems.Add(Text.Format(key, record.Title));
            }
        }

        var seconds = (record.ElapsedMs / 1000.0).ToString("0", CultureInfo.InvariantCulture);
        var last = Text.Format("video.last", record.Title, Text.Usd(record.TotalUsd),
            TimeSpan.FromMilliseconds(record.ElapsedMs).ToString(@"m\:ss", CultureInfo.InvariantCulture));
        var done = Text.Format("video.done", record.Title, Text.Usd(record.TotalUsd), seconds);
        Activity.Add(ActivityLevel.Info, done, Text.Format("video.done", ActivityPlaceholders.Title, Text.Usd(record.TotalUsd), seconds));
        Notifier.Notify(new AppNotification(problems.Count == 0 ? NotificationKind.Done : NotificationKind.Warning, Text["video.done.title"],
            string.Join("\n", problems.Prepend(done))));
        return last;
    }

    /// <summary>
    /// A failure inside the pipeline (it wrote the cause with its step and code; the activity line goes to the log too): the red line, then
    /// the warnings gathered before the failure (narration off…), then one notification with the reason and what was paid.
    /// </summary>
    public override string Failed(string title, VideoException failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        var reason = failures.Reason(failure.Code, failure.Message, failure.SpentUsd);
        var line = FailureLine(title, reason, failure.SpentUsd);
        var noted = new List<string>();
        foreach (var key in Problems.Where(p => failure.Warnings.Contains(p.Code)).Select(p => p.NotedKey))
        {
            noted.Add(Text.Format("video.failed.noted", title, Text[key]));
            Activity.Add(ActivityLevel.Warning, noted[^1], Text.Format("video.failed.noted", ActivityPlaceholders.Title, Text[key]));
        }

        Notify(line, noted);
        return Text.Format("video.last.failed", title, Text.Usd(failure.SpentUsd));
    }

    /// <summary>
    /// A failure with night mode off: the video's own red line and notification said why, so the stop is a yellow line under it (its
    /// notification stays the last one). Three failures in a row in night mode: a red line and a notification of their own. The memory
    /// question's Cancel: a yellow line.
    /// </summary>
    public override string? Ended(QueueRunResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        switch (result.End)
        {
            case QueueRunEnd.Failed:
                Activity.Add(ActivityLevel.Warning, Text["video.queue.stopped.error"]);
                return Text["video.queue.stopped.error"];
            case QueueRunEnd.FailuresInRow:
                var status = Text.Format("video.queue.stopped.night", VideoQueueRunner.FailuresInRow);
                Activity.Add(ActivityLevel.Error, status);
                Notifier.Notify(new AppNotification(NotificationKind.Failed, Text["video.queue.stopped.title"], status));
                return status;
            case QueueRunEnd.Stopped:
                Activity.Add(ActivityLevel.Warning, Text["video.queue.stopped.memory"]);
                return Text["video.queue.stopped.memory"];
            default:
                return null;
        }
    }
}
