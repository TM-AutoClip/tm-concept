using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Search;

/// <inheritdoc cref="ISearchPickers" />
public sealed class SearchPickers(ISearchMatcher matcher, IAppText text) : ISearchPickers
{
    /// <inheritdoc />
    public ISearchablePicker<TOption> Create<TOption>(string placeholderKey)
        where TOption : class, ISearchOption
    {
        ArgumentException.ThrowIfNullOrEmpty(placeholderKey);
        return new SearchablePickerViewModel<TOption>(matcher, text, placeholderKey);
    }
}
