namespace TMConcept.Core.ConceptTypes;

/// <summary>
/// What the concept prompt says of the concept types: <see cref="Catalog"/> every type with its line (one per line, each after a line break:
/// it stands in the fixed part, so the cache holds), <see cref="Chosen"/> the type the user chose for every concept ("list: …"; null = the
/// model chooses one per concept), <see cref="ChosenId"/> its id (empty = none).
/// </summary>
public sealed record ConceptTypeGuide(string Catalog, string? Chosen, string ChosenId) : IConceptTypeGuide
{
    /// <summary>No types (a prompt built without the catalog).</summary>
    public static ConceptTypeGuide None { get; } = new(string.Empty, null, string.Empty);
}
