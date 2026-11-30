namespace TMConcept.Core.ConceptTypes;

/// <summary>A popular belief checked against the facts: the claim, the evidence, what is true.</summary>
public sealed class MythFactConceptType : ConceptTypeBase
{
    /// <inheritdoc />
    public override string Id => ConceptTypeIds.MythFact;

    /// <inheritdoc />
    public override int Order => 60;
}
