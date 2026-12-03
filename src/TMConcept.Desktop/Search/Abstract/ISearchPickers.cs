using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Search;

/// <summary>
/// Makes the searchable drop-down lists of the pages (music 3: one control for every list long enough to need a search box; the first is the
/// video page's "Müziklerim"): a new, empty list with its own placeholder text (<see cref="ISearchablePicker{TOption}.Load"/> fills it). Review
/// of music 3: the list is handed out as its contract, typed by its entry.
/// </summary>
public interface ISearchPickers
{
    /// <summary>A new, empty list of <typeparamref name="TOption"/>; <paramref name="placeholderKey"/> is the text key shown while nothing is chosen.</summary>
    ISearchablePicker<TOption> Create<TOption>(string placeholderKey)
        where TOption : class, ISearchOption;
}
