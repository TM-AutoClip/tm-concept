using System.Collections.ObjectModel;
using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The production queue of the video page (0.1.88, big classes 1: a part of <see cref="VideoViewModel"/>): its rows (up and down order, back
/// to approved), the queued concepts, and the stored queue items it adds, removes and orders. A click on a row shows its concept read-only in
/// the detail panel (the page decides, <see cref="Picked"/>).
/// </summary>
public interface IVideoQueueList : IViewModel
{
    /// <summary>The queue rows.</summary>
    ObservableCollection<QueueRowViewModel> Rows { get; }

    /// <summary>The row chosen.</summary>
    QueueRowViewModel? Selected { get; set; }

    /// <summary>"Production queue (3)".</summary>
    string Header { get; }

    /// <summary>What the empty queue says (empty when it has items).</summary>
    string Empty { get; }

    /// <summary>The user chose a row: its concept as a card (not raised by <see cref="Mark"/>).</summary>
    event EventHandler<ConceptCardViewModel>? Picked;

    /// <summary>Whether the concept <paramref name="conceptId"/> is queued now.</summary>
    bool Holds(Guid conceptId);

    /// <summary>
    /// Shows <paramref name="items"/> with the fewest changes: a row still in the queue keeps its object (the running item keeps its stages and
    /// stays locked, a failed one keeps its error); a new row shows its last failure. <paramref name="queued"/> are the queued concepts.
    /// </summary>
    void Apply(IReadOnlyList<QueueItem> items, IReadOnlyList<Concept> queued);

    /// <summary>Marks the row of <paramref name="card"/> (or none) without opening anything again.</summary>
    void Mark(ConceptCardViewModel? card);

    /// <summary>The stored queue items of <paramref name="profileId"/>, in their order.</summary>
    Task<IReadOnlyList<QueueItem>> ReadAsync(Guid profileId);

    /// <summary>Stores a queue item for <paramref name="conceptId"/> at the end of the queue of <paramref name="profileId"/>.</summary>
    Task AddAsync(Guid profileId, Guid conceptId);

    /// <summary>Removes the stored item of <paramref name="row"/>.</summary>
    Task RemoveAsync(QueueRowViewModel row);

    /// <summary>Moves <paramref name="row"/> by <paramref name="step"/> places and stores the order (nothing past the queue's ends).</summary>
    Task MoveAsync(Guid profileId, QueueRowViewModel row, int step);
}
