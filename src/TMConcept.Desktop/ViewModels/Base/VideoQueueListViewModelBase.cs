using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Concepts;
using TMConcept.Core.Videos;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The queue's rows and queued concepts (<see cref="IVideoQueueList"/>): a row chosen by the user picks its concept, one marked by the page
/// does not; a subclass makes the card of a concept, the rows and the stored items.
/// </summary>
public abstract partial class VideoQueueListViewModelBase : ViewModelBase, IVideoQueueList
{
    private readonly Dictionary<Guid, Concept> _queued = [];
    private bool _marking;

    /// <inheritdoc />
    public ObservableCollection<QueueRowViewModel> Rows { get; } = [];

    /// <inheritdoc />
    [ObservableProperty]
    public partial QueueRowViewModel? Selected { get; set; }

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Header { get; protected set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Empty { get; protected set; } = string.Empty;

    /// <inheritdoc />
    public event EventHandler<ConceptCardViewModel>? Picked;

    /// <inheritdoc />
    public bool Holds(Guid conceptId) => _queued.ContainsKey(conceptId);

    /// <inheritdoc />
    public void Apply(IReadOnlyList<QueueItem> items, IReadOnlyList<Concept> queued)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(queued);
        _queued.Clear();
        foreach (var concept in queued)
        {
            _queued.TryAdd(concept.Id, concept);
        }

        ApplyRows(items, _queued);
    }

    /// <inheritdoc />
    public void Mark(ConceptCardViewModel? card)
    {
        _marking = true;
        try
        {
            Selected = card is null ? null : Rows.FirstOrDefault(r => r.Item.ConceptId == card.Id);
        }
        finally
        {
            _marking = false;
        }
    }

    /// <inheritdoc />
    public abstract Task<IReadOnlyList<QueueItem>> ReadAsync(Guid profileId);

    /// <inheritdoc />
    public abstract Task AddAsync(Guid profileId, Guid conceptId);

    /// <inheritdoc />
    public abstract Task RemoveAsync(QueueRowViewModel row);

    /// <inheritdoc />
    public abstract Task MoveAsync(Guid profileId, QueueRowViewModel row, int step);

    /// <summary>Brings the rows to <paramref name="items"/> (titles from <paramref name="queued"/>) and writes the header.</summary>
    protected abstract void ApplyRows(IReadOnlyList<QueueItem> items, IReadOnlyDictionary<Guid, Concept> queued);

    /// <summary>The card of a queued concept, shown read-only in the detail panel.</summary>
    protected abstract ConceptCardViewModel Card(Concept concept);

    partial void OnSelectedChanged(QueueRowViewModel? value)
    {
        if (value is not null && !_marking && _queued.TryGetValue(value.Item.ConceptId, out var concept))
        {
            Picked?.Invoke(this, Card(concept));
        }
    }
}
