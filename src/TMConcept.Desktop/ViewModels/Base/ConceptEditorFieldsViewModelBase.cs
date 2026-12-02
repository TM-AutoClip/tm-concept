using CommunityToolkit.Mvvm.ComponentModel;
using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The editor's fields (<see cref="IConceptEditorFields"/>): the texts as opened are kept to tell a change; the limits are the concept
/// limits; a subclass gives the placeholders in the interface language.
/// </summary>
public abstract partial class ConceptEditorFieldsViewModelBase : ViewModelBase, IConceptEditorFields
{
    private string _openedTitle = string.Empty;
    private string _openedSummary = string.Empty;
    private string _openedContent = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string EditHeadline { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string EditSummary { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string EditText { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string EditStatus { get; set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string EditNotice { get; private set; } = string.Empty;

    /// <inheritdoc />
    [ObservableProperty]
    public partial string EditInfo { get; private set; } = string.Empty;

    /// <inheritdoc />
    public int EditHeadlineMax => ConceptLimits.TitleHardMax;

    /// <inheritdoc />
    public int EditSummaryMax => ConceptLimits.SummaryMax;

    /// <inheritdoc />
    public int EditMax => ConceptLimits.ContentMax;

    /// <inheritdoc />
    public abstract IReadOnlyList<MarkerOption> Placeholders { get; }

    /// <inheritdoc />
    public bool FromAi { get; private set; }

    /// <inheritdoc />
    public bool Changed => FromAi || !string.Equals(EditHeadline, _openedTitle, StringComparison.Ordinal)
        || !string.Equals(EditSummary, _openedSummary, StringComparison.Ordinal) || !string.Equals(EditText, _openedContent, StringComparison.Ordinal);

    /// <inheritdoc />
    public void Open(string title, string summary, string content, string info, string notice, bool fromAi)
    {
        EditHeadline = title;
        EditSummary = summary;
        EditText = content;
        _openedTitle = title;
        _openedSummary = summary;
        _openedContent = content;
        FromAi = fromAi;
        EditStatus = string.Empty;
        EditInfo = info;
        EditNotice = notice;
    }

    /// <inheritdoc />
    public void Close()
    {
        EditNotice = string.Empty;
        EditInfo = string.Empty;
        EditStatus = string.Empty;
        FromAi = false;
    }
}
