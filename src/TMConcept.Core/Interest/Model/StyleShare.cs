namespace TMConcept.Core.Interest;

/// <summary>One concept type's share of the liked tellings in percent (release 3; <see cref="ConceptTypes.ConceptTypeIds"/>).</summary>
public sealed record StyleShare(string ConceptType, int Percent) : IStyleShare;
