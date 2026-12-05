using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <inheritdoc cref="IVideoQueueRun" />
public sealed class VideoQueueRun(IVideoItemProducer producer, IVideoPreparation preparation, IVideoQueueRunner runner, IVideoOutcomeReport report,
    IVideoPipeline pipeline, IActivityLog activity, IAppText text, ILogger<VideoQueueRun> logger, IQueueDirectionCheck directions)
    : VideoQueueRunBase(producer)
{
    /// <inheritdoc />
    public override async Task AllAsync(Guid profileId, string? missing, IVideoRunHost host, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(host);
        var items = await host.QueueList.ReadAsync(profileId).ConfigureAwait(true);

        // Group audit "yön": the queued videos of the direction not shown need their template and code model too.
        missing ??= await directions.MissingAsync(profileId, items, cancellationToken).ConfigureAwait(true);
        if (items.Count == 0 || missing is not null)
        {
            // 0.1.15 ended at once without a word on an empty queue.
            Refuse(host, items.Count == 0 ? text["video.queue.empty"] : missing!);
            return;
        }

        if (!await PrepareAsync(items, host, cancellationToken).ConfigureAwait(true))
        {
            return;
        }

        await WarnCoverGapAsync(profileId, items, cancellationToken).ConfigureAwait(true);

        // The queue is read again before every item: ✕, ↑↓ and new items during the run count; a failed item is tried once per press.
        var tried = new HashSet<Guid>();
        var result = await runner.RunAsync(async _ =>
        {
            var next = (await host.QueueList.ReadAsync(profileId).ConfigureAwait(true)).FirstOrDefault(i => !tried.Contains(i.Id));
            if (next is null)
            {
                return null;
            }

            tried.Add(next.Id);
            if (host.QueueList.Rows.FirstOrDefault(r => r.Item.Id == next.Id) is { } row)
            {
                return row;
            }

            await host.ReloadAsync().ConfigureAwait(true);
            return host.QueueList.Rows.FirstOrDefault(r => r.Item.Id == next.Id) ?? new QueueRowViewModel(next, "?");
        }, (row, token) => ProduceAsync(row, host, token), host.ItemRun.NightMode, cancellationToken).ConfigureAwait(true);
        if (report.Ended(result) is { } end)
        {
            host.Status = end;
        }
    }

    /// <inheritdoc />
    public override async Task OneAsync(QueueRowViewModel row, IVideoRunHost host, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(host);
        if (await directions.MissingAsync(row.Item.ProfileId, [row.Item], cancellationToken).ConfigureAwait(true) is { } missing)
        {
            Refuse(host, missing);
            return;
        }

        if (!await PrepareAsync([row.Item], host, cancellationToken).ConfigureAwait(true))
        {
            return;
        }

        await WarnCoverGapAsync(row.Item.ProfileId, [row.Item], cancellationToken).ConfigureAwait(true);
        if (await ProduceAsync(row, host, cancellationToken).ConfigureAwait(true) == QueueItemOutcome.Stopped)
        {
            host.Status = text["video.queue.stopped.memory"];
        }
    }

    /// <inheritdoc />
    public override async Task AfterQueueAsync()
    {
        try
        {
            // A server would otherwise keep the last local model on the card for its own idle time, LM Studio for good.
            await pipeline.FreeCardAsync(CancellationToken.None).ConfigureAwait(true);

            // Work files older than their keep time go now too (until 0.1.28 only at the next start).
            await Task.Run(pipeline.CleanOld).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            logger.LogWarning(ex, "The graphics card could not be freed or the old work files cleaned after the queue");
        }
    }

    /// <inheritdoc />
    protected override async Task Guarded(IVideoRunHost host, Func<Task> work)
    {
        try
        {
            await work().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The video page could not be updated");
            host.Status = text.Format("error.generic", ex.Message);
        }
    }

    /// <summary>
    /// Makes the page's choices ready for the given queue items, after a choice changed a moment ago is stored. Declined, failed or
    /// cancelled: the items get the reason and nothing is made.
    /// </summary>
    private async Task<bool> PrepareAsync(IReadOnlyList<QueueItem> items, IVideoRunHost host, CancellationToken cancellationToken)
    {
        // A choice changed a moment ago is stored before any video reads it.
        await host.Bar.Saves.ConfigureAwait(true);
        if (await preparation.PrepareAsync(host.Bar.Picker, host.Bar.RequiredModels, cancellationToken).ConfigureAwait(true) is not { } reason)
        {
            host.Status = string.Empty;
            return true;
        }

        foreach (var row in host.QueueList.Rows.Where(r => items.Any(i => i.Id == r.Item.Id)))
        {
            row.Error = text["video.error.missing"] + " " + reason;
        }

        host.Status = reason;
        activity.Add(ActivityLevel.Warning, text["video.error.missing"] + " " + reason);
        return false;
    }

    /// <summary>
    /// Plan 0.1.94: "Kapak da üret" is on but a direction of the queue other than the shown one has no cover models: the activity panel says
    /// that its videos are made without a cover (the queue is not held up for an optional step).
    /// </summary>
    private async Task WarnCoverGapAsync(Guid profileId, IReadOnlyList<QueueItem> items, CancellationToken cancellationToken)
    {
        if (await directions.CoverGapAsync(profileId, items, cancellationToken).ConfigureAwait(true) is { } gap)
        {
            activity.Add(ActivityLevel.Warning, gap);
        }
    }

    /// <summary>A press that cannot run: the reason on the page's (red) status line and in the activity panel.</summary>
    private void Refuse(IVideoRunHost host, string reason)
    {
        host.Status = reason;
        activity.Add(ActivityLevel.Warning, reason);
    }
}
