using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The approved list's state (<see cref="IVideoApprovedList"/>): a row chosen by the user is <see cref="Picked"/>, one marked by the page
/// is not; a row leaving the list sets the choice to nothing, which picks nothing. What was read last is kept, so the direction chosen on the
/// page (plan 0.1.91) filters it again in memory (<see cref="FollowShapeAsync"/>). A subclass says which direction is chosen, fills the list and writes
/// its header.
/// </summary>
public abstract partial class VideoApprovedListViewModelBase : ViewModelBase, IVideoApprovedList
{
    private bool _marking;
    private IReadOnlyList<Concept> _read = [];
    private ConceptDetailViewModel? _detail;
    private Func<ConceptCardViewModel, bool> _listed = _ => false;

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
    public void Apply(IReadOnlyList<Concept> approved, ConceptCardViewModel? open)
    {
        ArgumentNullException.ThrowIfNull(approved);
        _read = approved;
        ApplyShown([.. _read.Where(Shows)], open);
    }

    /// <inheritdoc />
    public void Attach(ConceptDetailViewModel detail, Func<ConceptCardViewModel, bool> listed)
    {
        _detail = detail;
        _listed = listed;
    }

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

    /// <summary>Whether <paramref name="concept"/> belongs to the direction chosen on the page.</summary>
    protected abstract bool Shows(Concept concept);

    /// <summary>Whether the panel's open <paramref name="concept"/> closes after another direction was chosen (the pages' one rule).</summary>
    protected abstract bool Closes(Concept concept, bool listed, bool unsaved);

    /// <summary>
    /// Another direction was chosen: the panel's open concept closes by the rule, then what was read last is shown of the direction chosen
    /// now (nothing is read again) with the panel's card now, and its row is marked.
    /// </summary>
    protected async Task FollowShapeAsync()
    {
        if (_detail is { Card: { } open } detail && Closes(open.Concept, _listed(open), detail.Unsaved))
        {
            await detail.LoadAsync(null).ConfigureAwait(true);
        }

        ApplyShown([.. _read.Where(Shows)], _detail?.Card);
        Mark(_detail?.Card);
    }

    /// <summary>Shows <paramref name="approved"/> (already of the chosen direction) with the fewest changes and writes the header.</summary>
    protected abstract void ApplyShown(IReadOnlyList<Concept> approved, ConceptCardViewModel? open);

    partial void OnSelectedChanged(ConceptCardViewModel? value)
    {
        // A row leaving the list sets the selection to nothing: the panel keeps its concept.
        if (value is not null && !_marking)
        {
            Picked?.Invoke(this, value);
        }
    }
}
