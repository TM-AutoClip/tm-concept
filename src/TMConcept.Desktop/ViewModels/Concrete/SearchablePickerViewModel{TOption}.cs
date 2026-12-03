using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Search;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// A searchable drop-down list, one component for every list too long to scroll through (music 3, 3 Dec 2026; TODO "video sayfası müziği" (4):
/// "Müziklerim'den seç — aranabilir açılır liste, 100+ parça olabilir"): the chosen entry on a button; opened, a search box over the entries
/// that match what is typed (<see cref="ISearchMatcher"/>: every word, any order, Turkish letters and case folded) in a list that draws only
/// what is on screen. A click on an entry or Enter (the first one shown) chooses it and closes the list. Filling the list never raises
/// <see cref="Chosen"/>; a choice of the user does. The view is <c>Views/SearchablePickerView</c> (it binds <see cref="ISearchablePicker"/>).
/// Review of music 3: typed by its entry (<typeparamref name="TOption"/>), used only through <see cref="ISearchablePicker{TOption}"/>.
/// </summary>
/// <typeparam name="TOption">The kind of entry.</typeparam>
public sealed partial class SearchablePickerViewModel<TOption> : ViewModelBase, ISearchablePicker<TOption>
    where TOption : class, ISearchOption
{
    private readonly ISearchMatcher _matcher;
    private readonly IAppText _text;
    private readonly string _placeholderKey;

    /// <summary>Creates the empty list (<see cref="Load"/> fills it); <paramref name="placeholderKey"/> is shown while nothing is chosen.</summary>
    public SearchablePickerViewModel(ISearchMatcher matcher, IAppText text, string placeholderKey)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrEmpty(placeholderKey);
        _matcher = matcher;
        _text = text;
        _placeholderKey = placeholderKey;
    }

    /// <inheritdoc />
    public event EventHandler? Chosen;

    /// <inheritdoc />
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Empty), nameof(CountText))]
    public partial IReadOnlyList<TOption> Options { get; private set; } = [];

    /// <inheritdoc />
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText), nameof(NoMatch))]
    [NotifyCanExecuteChangedFor(nameof(PickFirstCommand))]
    public partial IReadOnlyList<TOption> Shown { get; private set; } = [];

    /// <inheritdoc />
    [ObservableProperty]
    public partial string Query { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedLabel), nameof(SelectedDetail), nameof(HasDetail))]
    public partial TOption? Selected { get; private set; }

    /// <inheritdoc />
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <inheritdoc />
    /// <remarks>Only an entry of this list's kind is chosen (the view's list shows nothing else).</remarks>
    public ISearchOption? Picked
    {
        get => null;
        set
        {
            if (value is TOption option)
            {
                Pick(option);
            }
        }
    }

    /// <inheritdoc />
    public string SelectedLabel => Selected?.Label ?? _text[_placeholderKey];

    /// <inheritdoc />
    public string SelectedDetail => Selected?.Detail ?? string.Empty;

    /// <inheritdoc />
    public bool HasDetail => SelectedDetail.Length > 0;

    /// <inheritdoc />
    public bool Empty => Options.Count == 0;

    /// <inheritdoc />
    public bool NoMatch => Options.Count > 0 && Shown.Count == 0;

    /// <inheritdoc />
    public string CountText => _text.Format("search.picker.count", Shown.Count, Options.Count);

    /// <inheritdoc />
    IReadOnlyList<ISearchOption> ISearchablePicker.Shown => Shown;

    /// <inheritdoc />
    public void Load(IReadOnlyList<TOption> options, TOption? selected)
    {
        ArgumentNullException.ThrowIfNull(options);
        Options = options;
        Selected = selected is not null && options.Contains(selected) ? selected : null;
        Query = string.Empty;
        Filter();
    }

    /// <inheritdoc />
    public void Pick(TOption? option)
    {
        if (option is null)
        {
            return;
        }

        Selected = option;
        IsOpen = false;
        Query = string.Empty;
        OnPropertyChanged(nameof(Picked));
        Chosen?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Chooses the first entry shown (Enter in the search box).</summary>
    [RelayCommand(CanExecute = nameof(CanPickFirst))]
    public void PickFirst() => Pick(Shown.FirstOrDefault());

    partial void OnQueryChanged(string value) => Filter();

    partial void OnIsOpenChanged(bool value)
    {
        // Opened anew: the whole list, the search box empty.
        if (value)
        {
            Query = string.Empty;
            Filter();
        }
    }

    private bool CanPickFirst() => Shown.Count > 0;

    private void Filter()
    {
        var query = Query;
        Shown = query.Trim().Length == 0 ? Options : [.. Options.Where(o => _matcher.Matches(query, [o.Label, o.Detail]))];
    }
}
