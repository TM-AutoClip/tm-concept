namespace TMConcept.Core.ConceptTypes;

/// <summary>How or why something works, step by step, from the visible to the hidden.</summary>
public sealed class ExplainerConceptType : ConceptTypeBase
{
    /// <inheritdoc />
    public override string Id => ConceptTypeIds.Explainer;

    /// <inheritdoc />
    public override int Order => 90;
}
