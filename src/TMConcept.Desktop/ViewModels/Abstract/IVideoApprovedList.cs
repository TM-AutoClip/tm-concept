using System.Collections.ObjectModel;
using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The approved concepts of the video page (0.1.88, big classes 1: a part of <see cref="VideoViewModel"/>): a click opens a concept in the
/// detail panel (the page decides, <see cref="Picked"/>); "Add to queue" on a row queues it.
/// </summary>
public interface IVideoApprovedList : IViewModel
{
    /// <summary>The approved concepts.</summary>
    ObservableCollection<ConceptCardViewModel> Items { get; }

    /// <summary>The row chosen (its concept is in the detail panel).</summary>
    ConceptCardViewModel? Selected { get; set; }

    /// <summary>"Approved (6)".</summary>
    string Header { get; }

    /// <summary>What the empty list says (empty when it has concepts).</summary>
    string Empty { get; }

    /// <summary>The user chose a row (not raised by <see cref="Mark"/>).</summary>
    event EventHandler<ConceptCardViewModel>? Picked;

    /// <summary>
    /// Shows <paramref name="approved"/> with the fewest changes: a card still listed keeps its object (and <paramref name="open"/>, the
    /// panel's card, is reused when it is listed again), so the open concept stays. Only the concepts of the direction chosen on the page are
    /// listed (plan 0.1.91); another choice shows them again from this read, without a new one.
    /// </summary>
    void Apply(IReadOnlyList<Concept> approved, ConceptCardViewModel? open);

    /// <summary>
    /// Follows another direction chosen on the switch with the page's panel (plan 0.1.91 review): the panel's open concept closes by the
    /// pages' one rule (<see cref="Shapes.IShapeFilter.Closes"/>; <paramref name="listed"/> = the page still lists it elsewhere), then the
    /// list shows what was read last of the chosen direction with the panel's card now (list and panel keep one object) and marks its row.
    /// </summary>
    void Attach(ConceptDetailViewModel detail, Func<ConceptCardViewModel, bool> listed);

    /// <summary>Marks the row of <paramref name="card"/> (or none) without opening anything again.</summary>
    void Mark(ConceptCardViewModel? card);
}
