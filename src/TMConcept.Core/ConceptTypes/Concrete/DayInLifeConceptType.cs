namespace TMConcept.Core.ConceptTypes;

/// <summary>One ordinary day of a person of the subject, from morning to night.</summary>
public sealed class DayInLifeConceptType : ConceptTypeBase
{
    /// <inheritdoc />
    public override string Id => ConceptTypeIds.DayInLife;

    /// <inheritdoc />
    public override int Order => 80;
}
