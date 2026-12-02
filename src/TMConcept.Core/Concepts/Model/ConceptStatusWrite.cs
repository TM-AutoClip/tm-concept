namespace TMConcept.Core.Concepts;

/// <summary>The store set <paramref name="Status"/> on <paramref name="Ids"/> (with <paramref name="Reason"/> for the trash).</summary>
public readonly record struct ConceptStatusWrite(IReadOnlyCollection<Guid> Ids, ConceptStatus Status, TrashReason Reason);
