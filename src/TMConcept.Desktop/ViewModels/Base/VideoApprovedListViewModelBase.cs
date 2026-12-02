using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The approved list's state (<see cref="IVideoApprovedList"/>): a row chosen by the user is <see cref="Picked"/>, one marked by the page
/// is not; a row leaving the list sets the choice to nothing, which picks nothing. A subclass fills the list and writes its header.
/// </summary>
public abstract partial class VideoApprovedListViewModelBase : ViewModelBase, IVideoApprovedList
{
    private bool _marking;

    /// <inheritdoc />
    public ObservableCollection<ConceptCardViewModel> Items { get; } = [];

    /// <inheritdoc />
    [ObservableProperty]
    public partial ConceptCardViewModel? Selected { get; set; }

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Header { get; protected set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Empty { get; protected set; } = string.Empty;

    /// <inheritdoc />
    public event EventHandler<ConceptCardViewModel>? Picked;

    /// <inheritdoc />
    public abstract void Apply(IReadOnlyList<Concept> approved, ConceptCardViewModel? open);

    /// <inheritdoc />
    public void Mark(ConceptCardViewModel? card)
    {
        _marking = true;
        try
        {
            Selected = card is not null && Items.Contains(card) ? card : null;
        }
        finally
        {
            _marking = false;
        }
    }

    partial void OnSelectedChanged(ConceptCardViewModel? value)
    {
        // A row leaving the list sets the selection to nothing: the panel keeps its concept.
        if (value is not null && !_marking)
        {
            Picked?.Invoke(this, value);
        }
    }
}
