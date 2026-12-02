namespace TMConcept.Core.Concepts;

/// <summary>
/// A status change the board already shows (<see cref="IConceptBoard.Apply"/>) and has not written yet: the concepts by id, the new status,
/// the changes the pages were told (empty for concepts the board does not hold) and, for each of them at the same index, what it replaced
/// (0.1.82 review: carried with the edit, so two equal changes in flight never share one entry).
/// </summary>
public readonly record struct ConceptEdit(IReadOnlyCollection<Guid> Ids, ConceptStatus Status, IReadOnlyList<ConceptChange> Changes,
    IReadOnlyList<ConceptPrior> Before);
