using TMConcept.Core.Videos;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// The item a run is on (<see cref="IVideoQueueRun"/>): one video at a time, its item marked while it is made and the page's lists read
/// again right after it (0.1.23: they changed only after leaving the page and coming back, because the page skips its own change event while
/// it runs). A subclass prepares, picks the items and ends the run.
/// </summary>
public abstract class VideoQueueRunBase(IVideoItemProducer producer) : IVideoQueueRun
{
    private Guid? _running;

    /// <inheritdoc />
    public bool IsRunning(Guid itemId) => _running == itemId;

    /// <inheritdoc />
    public abstract Task AllAsync(Guid profileId, string? missing, IVideoRunHost host, CancellationToken cancellationToken);

    /// <inheritdoc />
    public abstract Task OneAsync(QueueRowViewModel row, IVideoRunHost host, CancellationToken cancellationToken);

    /// <inheritdoc />
    public abstract Task AfterQueueAsync();

    /// <summary>Makes one row's video; the page's lists follow it at once (a made one leaves the queue, a failed one keeps its row).</summary>
    protected async Task<QueueItemOutcome> ProduceAsync(QueueRowViewModel row, IVideoRunHost host, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(row);
        ArgumentNullException.ThrowIfNull(host);
        _running = row.Item.Id;
        QueueItemOutcome outcome;
        try
        {
            outcome = await producer.ProduceAsync(row, host.ItemRun, cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _running = null;
        }

        await Guarded(host, host.ReloadAsync).ConfigureAwait(true);
        return outcome;
    }

    /// <summary>Runs <paramref name="work"/>, a failure logged and shown on <paramref name="host"/>'s status line (never thrown).</summary>
    protected abstract Task Guarded(IVideoRunHost host, Func<Task> work);
}
