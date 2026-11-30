namespace TMConcept.Core.ConceptTypes;

/// <summary>The concept types from DI: the list the concept page offers, the type of a stored id and the types' part of the concept prompt.</summary>
public interface IConceptTypeCatalog
{
    /// <summary>Every type in its order.</summary>
    IReadOnlyList<IConceptType> All { get; }

    /// <summary>The type of a stored or answered id; null for an empty, unknown or removed id (the model chooses, or the concept has none).</summary>
    IConceptType? Find(string? id);

    /// <summary>
    /// The types' part of a concept prompt in <paramref name="language"/>: every type as "- id: line" (the fixed part) and, when the user chose
    /// <paramref name="chosenId"/>, that type's line for every concept (null = the model chooses per concept).
    /// </summary>
    ConceptTypeGuide Guide(string? chosenId, string language);
}
