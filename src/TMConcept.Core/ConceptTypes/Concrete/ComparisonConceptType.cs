namespace TMConcept.Core.ConceptTypes;

/// <summary>Two things side by side, point by point, with a clear verdict.</summary>
public sealed class ComparisonConceptType : ConceptTypeBase
{
    /// <inheritdoc />
    public override string Id => ConceptTypeIds.Comparison;

    /// <inheritdoc />
    public override int Order => 50;
}
