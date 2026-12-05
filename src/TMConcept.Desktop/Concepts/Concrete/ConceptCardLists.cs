using TMConcept.Core.Concepts;
using TMConcept.Core.Scenes;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Shapes;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <inheritdoc cref="IConceptCardLists" />
public sealed class ConceptCardLists(IAppText text, ISceneFormat format, IShapeFilter shapes) : ConceptCardListsBase
{
    /// <inheritdoc />
    protected override ConceptCardViewModel Card(Concept concept) => new(concept, text, format);

    /// <inheritdoc />
    protected override bool Shows(Concept concept) => shapes.Shows(concept);
}
