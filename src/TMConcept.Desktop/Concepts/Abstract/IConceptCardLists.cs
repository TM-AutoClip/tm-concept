using System.Collections.ObjectModel;
using TMConcept.Core.Concepts;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The two lists of the concept page (big classes 2: a part of <see cref="ConceptsViewModel"/>): the new concepts and the approved ones (all
/// of them, and those the search shows), both in the store's order, the highest number (the newest) first. A card keeps its object while it
/// is listed (the open concept stays open, the scroll position stays).
/// </summary>
public interface IConceptCardLists
{
    /// <summary>The new concepts, the newest first.</summary>
    ObservableCollection<ConceptCardViewModel> New { get; }

    /// <summary>The approved concepts the search shows, the newest first.</summary>
    ObservableCollection<ConceptCardViewModel> Approved { get; }

    /// <summary>How many concepts are approved (the search left aside).</summary>
    int ApprovedCount { get; }

    /// <summary>Whether <paramref name="card"/> is new or approved (shown by the search or not).</summary>
    bool Holds(ConceptCardViewModel card);

    /// <summary>Adds the new concepts of a batch that are not listed yet (of the chosen direction, plan 0.1.91), each at its place by number.</summary>
    void AddNew(IEnumerable<Concept> accepted);

    /// <summary>
    /// Moves <paramref name="card"/> to the list of <paramref name="status"/> (or out of both) at its place by number and shows the approved
    /// ones the search finds; the shown list it left and its index there (null when it was in neither).
    /// </summary>
    (IList<ConceptCardViewModel>? From, int Index) Move(ConceptCardViewModel card, ConceptStatus status, string search);

    /// <summary>
    /// Rebuilds both lists from a read of the store (no await inside: a reload and a batch arriving at the same time cannot add a card twice);
    /// a card still listed, or the open one (<paramref name="open"/>), keeps its object and takes its stored status. Only the concepts of the
    /// direction chosen on the page are listed (plan 0.1.91).
    /// </summary>
    void Apply(IReadOnlyList<Concept> fresh, IReadOnlyList<Concept> approved, ConceptCardViewModel? open, string search);

    /// <summary>Shows the approved concepts whose title holds <paramref name="search"/> (Turkish letters folded; empty = all).</summary>
    void Filter(string search);
}
