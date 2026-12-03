namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// A searchable drop-down list of one kind of entry (music 3; review of music 3: a page holds this contract, never the class — the video
/// page's "Müziklerim" is an <c>ISearchablePicker&lt;IMusicTrackOption&gt;</c>, so its chosen piece is a piece without a cast). Made by
/// <see cref="Search.ISearchPickers"/>.
/// </summary>
/// <typeparam name="TOption">The kind of entry.</typeparam>
public interface ISearchablePicker<TOption> : ISearchablePicker
    where TOption : class, ISearchOption
{
    /// <summary>Every entry, in the order given.</summary>
    IReadOnlyList<TOption> Options { get; }

    /// <summary>The entries that match <see cref="ISearchablePicker.Query"/>.</summary>
    new IReadOnlyList<TOption> Shown { get; }

    /// <summary>The chosen entry; null = none.</summary>
    TOption? Selected { get; }

    /// <summary>
    /// Fills the list with <paramref name="options"/> and chooses <paramref name="selected"/> (null or an entry not in the list = none); the
    /// search starts empty. Nothing is raised.
    /// </summary>
    void Load(IReadOnlyList<TOption> options, TOption? selected);

    /// <summary>Chooses <paramref name="option"/> (the user's choice), closes the list and empties the search.</summary>
    void Pick(TOption? option);
}
