namespace TMConcept.Core.ConceptTypes;

/// <summary>A calm documentary: context, cause, what happened, what it changed.</summary>
public sealed class DocumentaryConceptType : ConceptTypeBase
{
    /// <inheritdoc />
    public override string Id => ConceptTypeIds.Documentary;

    /// <inheritdoc />
    public override int Order => 40;
}
