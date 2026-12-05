using System.Collections.ObjectModel;
using TMConcept.Core.Concepts;
using TMConcept.Core.Text;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The page's lists (<see cref="IConceptCardLists"/>): the order by number, the move between them, the rebuild that keeps the cards and the
/// search; only the concepts of the direction chosen on the page are listed (plan 0.1.91); a subclass makes the card of a concept that is not
/// listed yet and says which direction is chosen.
/// </summary>
public abstract class ConceptCardListsBase : IConceptCardLists
{
    private readonly List<ConceptCardViewModel> _approved = [];

    /// <inheritdoc />
    public ObservableCollection<ConceptCardViewModel> New { get; } = [];

    /// <inheritdoc />
    public ObservableCollection<ConceptCardViewModel> Approved { get; } = [];

    /// <inheritdoc />
    public int ApprovedCount => _approved.Count;

    /// <inheritdoc />
    public bool Holds(ConceptCardViewModel card) => New.Contains(card) || _approved.Contains(card);

    /// <inheritdoc />
    public void AddNew(IEnumerable<Concept> accepted)
    {
        ArgumentNullException.ThrowIfNull(accepted);

        // Checked while adding: a concept twice in one batch is listed once.
        foreach (var concept in accepted.Where(c => Shows(c) && New.All(n => n.Id != c.Id)))
        {
            var card = Card(concept);
            New.Insert(Place(New, card), card);
        }
    }

    /// <inheritdoc />
    public (IList<ConceptCardViewModel>? From, int Index) Move(ConceptCardViewModel card, ConceptStatus status, string search)
    {
        ArgumentNullException.ThrowIfNull(card);
        IList<ConceptCardViewModel>? from = New.Contains(card) ? New : Approved.Contains(card) ? Approved : null;
        var index = from?.IndexOf(card) ?? -1;
        New.Remove(card);
        _approved.Remove(card);
        switch (status)
        {
            case ConceptStatus.New:
                New.Insert(Place(New, card), card);
                break;
            case ConceptStatus.Approved:
                _approved.Insert(Place(_approved, card), card);
                break;
        }

        Filter(search);
        return (from, index);
    }

    /// <inheritdoc />
    public void Apply(IReadOnlyList<Concept> fresh, IReadOnlyList<Concept> approved, ConceptCardViewModel? open, string search)
    {
        ArgumentNullException.ThrowIfNull(fresh);
        ArgumentNullException.ThrowIfNull(approved);
        var cards = New.Concat(_approved).GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First());
        if (open is not null)
        {
            cards.TryAdd(open.Id, open);
        }

        ConceptCardViewModel Kept(Concept concept)
        {
            if (!cards.TryGetValue(concept.Id, out var card))
            {
                return Card(concept);
            }

            card.Concept.Status = concept.Status;
            return card;
        }

        Collections.CollectionSync.Apply(New, fresh.Where(Shows).DistinctBy(c => c.Id).Select(Kept).ToList());
        _approved.Clear();
        _approved.AddRange(approved.Where(Shows).DistinctBy(c => c.Id).Select(Kept));
        Filter(search);
    }

    /// <inheritdoc />
    public void Filter(string search)
    {
        var folded = TurkishFold.Fold(search ?? string.Empty);
        Collections.CollectionSync.Apply(Approved, _approved.Where(c => folded.Length == 0 || TurkishFold.Fold(c.Title).Contains(folded, StringComparison.Ordinal)).ToList());
    }

    /// <summary>The card of a concept that is not listed yet.</summary>
    protected abstract ConceptCardViewModel Card(Concept concept);

    /// <summary>Whether <paramref name="concept"/> belongs to the direction chosen on the page (plan 0.1.91).</summary>
    protected abstract bool Shows(Concept concept);

    /// <summary>Where <paramref name="card"/> goes in <paramref name="list"/> so that it stays in the store's order (the highest number first).</summary>
    private static int Place(IList<ConceptCardViewModel> list, ConceptCardViewModel card)
    {
        var index = 0;
        while (index < list.Count && list[index].Concept.Number > card.Concept.Number)
        {
            index++;
        }

        return index;
    }
}
