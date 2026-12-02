using TMConcept.Core.Concepts;
using TMConcept.Core.Scenes;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <inheritdoc cref="IConceptCardLists" />
public sealed class ConceptCardLists(IAppText text, ISceneFormat format) : ConceptCardListsBase
{
    /// <inheritdoc />
    protected override ConceptCardViewModel Card(Concept concept) => new(concept, text, format);
}
