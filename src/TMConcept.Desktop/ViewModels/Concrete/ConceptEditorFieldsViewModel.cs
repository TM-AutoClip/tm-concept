using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IConceptEditorFields" />
public sealed class ConceptEditorFieldsViewModel(IAppText text) : ConceptEditorFieldsViewModelBase
{
    /// <inheritdoc />
    public override IReadOnlyList<MarkerOption> Placeholders => MarkerOptions.For(text);
}
