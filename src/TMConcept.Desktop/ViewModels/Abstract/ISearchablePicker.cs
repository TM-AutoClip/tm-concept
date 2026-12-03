using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// A searchable drop-down list as its view sees it (music 3; review of music 3: <c>Views/SearchablePickerView</c> binds this contract, never
/// the class, and reads the entries only as <see cref="ISearchOption"/>). A page holds the typed contract,
/// <see cref="ISearchablePicker{TOption}"/>, and gets its chosen entry as its own kind without a cast.
/// </summary>
public interface ISearchablePicker : INotifyPropertyChanged
{
    /// <summary>The user chose an entry (not raised while the list is filled).</summary>
    event EventHandler? Chosen;

    /// <summary>The entries that match <see cref="Query"/>.</summary>
    IReadOnlyList<ISearchOption> Shown { get; }

    /// <summary>What the user typed into the search box.</summary>
    string Query { get; set; }

    /// <summary>The list is open (the search box and the matching entries are shown).</summary>
    bool IsOpen { get; set; }

    /// <summary>
    /// The entry the list's selection points at: setting an entry chooses it (a click in the list); it reads as none, so the same entry can be
    /// clicked again and a list filtered anew starts without a selection.
    /// </summary>
    ISearchOption? Picked { get; set; }

    /// <summary>The button's text: the chosen entry's name, or the placeholder.</summary>
    string SelectedLabel { get; }

    /// <summary>The chosen entry's line (empty = none).</summary>
    string SelectedDetail { get; }

    /// <summary>The chosen entry has a line.</summary>
    bool HasDetail { get; }

    /// <summary>The list has no entry at all.</summary>
    bool Empty { get; }

    /// <summary>Something is typed and nothing matches it.</summary>
    bool NoMatch { get; }

    /// <summary>"12 / 140" (shown / all).</summary>
    string CountText { get; }

    /// <summary>Chooses the first entry shown (Enter in the search box).</summary>
    IRelayCommand PickFirstCommand { get; }
}
