using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// How one queued video ends (<see cref="IVideoItemProducer"/>): the row is locked while it is made; a pipeline failure keeps its reason and
/// what it paid with the queue item (the row still says it after a restart); the memory question's Cancel stops the whole queue; a cancel
/// stops after the running step; any other error fails the video the same way (night mode off: the queue stops on it, on: the next video is
/// made). The job's buffers go back to the system afterwards. A subclass makes the video.
/// </summary>
public abstract class VideoItemProducerBase(IQueueStore queue, IVideoOutcomeReport report, IVideoFailureText failures, IAppText text, Memory.IMemoryRelease memory,
    ILogger logger)
    : IVideoItemProducer
{
    /// <summary>The stored queue.</summary>
    protected IQueueStore Queue => queue;

    /// <summary>The log.</summary>
    protected ILogger Logger => logger;

    /// <summary>The report of the video's outcome.</summary>
    protected IVideoOutcomeReport Report => report;

    /// <summary>The app's texts.</summary>
    protected IAppText Text => text;

    /// <inheritdoc />
    public async Task<QueueItemOutcome> ProduceAsync(QueueRowViewModel row, IVideoItemRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(run);

        // The outcome so far: a video that was made stays made when what follows it (the queue item's removal, the report) fails.
        var outcome = new StrongBox<QueueItemOutcome>(QueueItemOutcome.Failed);
        row.Error = string.Empty;
        row.Busy = true;
        try
        {
            await MakeAsync(row, run, outcome, cancellationToken).ConfigureAwait(true);
        }
        catch (VideoException ex)
        {
            // The pipeline wrote the cause (with its step and code); the activity line goes to the log too.
            row.Item.LastErrorCode = ex.Code;
            row.Item.LastErrorDetail = ex.Message;
            row.Item.FailedUsd += ex.SpentUsd;
            await KeepFailureAsync(row.Item, ex).ConfigureAwait(true);
            row.Error = failures.Of(row.Item);
            run.Last.LastLine = report.Failed(row.Title, ex);
        }
        catch (MemoryShortfallCanceledException)
        {
            // Cancel in the memory question: the whole queue stops (the app stays open); the activity panel has the step already.
            logger.LogWarning("The queue stopped: the memory question was canceled before {Title}", row.Title);
            row.Error = text["video.queue.stopped.memory"];
            outcome.Value = QueueItemOutcome.Stopped;
        }
        catch (OperationCanceledException)
        {
            row.Error = text["video.canceled"];
            report.Canceled(row.Title);
            outcome.Value = QueueItemOutcome.Canceled;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            logger.LogError(ex, "Video failed");
            row.Error = ex.Message;
            report.Crashed(row.Title, ex);
        }
        finally
        {
            row.Busy = false;

            // The job's buffers (scene images, audio, model answers) are garbage now: give the memory back (small machines).
            memory.Now("a video job");
        }

        return outcome.Value;
    }

    /// <summary>
    /// Makes the video of <paramref name="row"/> and sets <paramref name="outcome"/> as it goes (Made once the video is made, Skipped for an
    /// item removed meanwhile; left Failed when it fails before it starts, which is reported here).
    /// </summary>
    protected abstract Task MakeAsync(QueueRowViewModel row, IVideoItemRun run, StrongBox<QueueItemOutcome> outcome, CancellationToken cancellationToken);

    private async Task KeepFailureAsync(QueueItem item, VideoException failure)
    {
        try
        {
            await queue.RecordFailureAsync(item.Id, failure.Code, failure.Message, failure.SpentUsd, CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The row shows it anyway; only after a restart it would be gone.
            logger.LogError(ex, "The failure of a queue item could not be kept");
        }
    }
}
