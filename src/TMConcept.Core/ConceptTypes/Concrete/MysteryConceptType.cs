namespace TMConcept.Core.ConceptTypes;

/// <summary>A question or riddle opened at the start and solved step by step, the answer near the end.</summary>
public sealed class MysteryConceptType : ConceptTypeBase
{
    /// <inheritdoc />
    public override string Id => ConceptTypeIds.Mystery;

    /// <inheritdoc />
    public override int Order => 30;
}
