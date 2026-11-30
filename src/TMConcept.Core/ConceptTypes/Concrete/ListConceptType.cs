namespace TMConcept.Core.ConceptTypes;

/// <summary>A ranked countdown ("5 …"): one striking item after the other, the best one last.</summary>
public sealed class ListConceptType : ConceptTypeBase
{
    /// <inheritdoc />
    public override string Id => ConceptTypeIds.List;

    /// <inheritdoc />
    public override int Order => 20;
}
