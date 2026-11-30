namespace TMConcept.Core.ConceptTypes;

/// <summary>"What if it had gone the other way": the real turning point, then a careful, labelled what-if.</summary>
public sealed class WhatIfConceptType : ConceptTypeBase
{
    /// <inheritdoc />
    public override string Id => ConceptTypeIds.WhatIf;

    /// <inheritdoc />
    public override int Order => 70;
}
