namespace TMConcept.Core.ConceptTypes;

/// <summary>The read side of <see cref="ConceptTypeGuide"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IConceptTypeGuide
{
    /// <summary>See <see cref="ConceptTypeGuide.Catalog"/>.</summary>
    string Catalog { get; }

    /// <summary>See <see cref="ConceptTypeGuide.Chosen"/>.</summary>
    string? Chosen { get; }

    /// <summary>See <see cref="ConceptTypeGuide.ChosenId"/>.</summary>
    string ChosenId { get; }
}
