namespace TMConcept.Core.ConceptTypes;

/// <summary>One story with a turn: a person or a moment, the stakes, the turn, the outcome.</summary>
public sealed class StoryConceptType : ConceptTypeBase
{
    /// <inheritdoc />
    public override string Id => ConceptTypeIds.Story;

    /// <inheritdoc />
    public override int Order => 10;
}
