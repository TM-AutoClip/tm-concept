using TMConcept.Core.Videos;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Videos;

/// <summary>
/// Makes one queued video (0.1.88, big classes 1: was the video page's own code). Everything is the choice of now: the video's settings (the
/// profile's template as it is stored now, its look, music and reference) and the profile's models saved when the run was prepared. An item
/// removed meanwhile is skipped and costs nothing; a failure keeps its reason and what it paid with the queue item.
/// </summary>
public interface IVideoItemProducer
{
    /// <summary>Makes <paramref name="row"/>'s video with the page's <paramref name="run"/> parts; how it ended.</summary>
    Task<QueueItemOutcome> ProduceAsync(QueueRowViewModel row, IVideoItemRun run, CancellationToken cancellationToken);
}
