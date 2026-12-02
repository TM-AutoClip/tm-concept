using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// A run of the video page's queue (0.1.88, big classes 1: was the page's own code): the choices are made ready first (<see cref="IVideoPreparation"/>),
/// then the videos are made one by one (<see cref="IVideoItemProducer"/>). Before each item the queue is read again, so a removed item is not
/// made, a new one is, and the order follows up and down; a failed item is tried once per press. How the run ended goes to the page's status
/// line (<see cref="IVideoOutcomeReport.Ended"/>).
/// </summary>
public interface IVideoQueueRun
{
    /// <summary>Whether the queue item <paramref name="itemId"/> is being made now (it cannot leave the queue).</summary>
    bool IsRunning(Guid itemId);

    /// <summary>
    /// Makes every queued video of <paramref name="profileId"/> in order; an empty queue or <paramref name="missing"/> (what must still be
    /// chosen) refuses on the page's status line and in the activity panel.
    /// </summary>
    Task AllAsync(Guid profileId, string? missing, IVideoRunHost host, CancellationToken cancellationToken);

    /// <summary>Makes <paramref name="row"/>'s video again (a failed row's "Try again").</summary>
    Task OneAsync(QueueRowViewModel row, IVideoRunHost host, CancellationToken cancellationToken);

    /// <summary>After the queue: the last local model leaves the graphics card and old work files go. Never throws (a failure is logged).</summary>
    Task AfterQueueAsync();
}
