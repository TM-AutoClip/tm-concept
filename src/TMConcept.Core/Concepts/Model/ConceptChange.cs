namespace TMConcept.Core.Concepts;

/// <summary>
/// One concept's change on the concept board (0.1.82, B3b): <paramref name="Old"/> is null for a concept that was just added,
/// <paramref name="New"/> null for one deleted for good; both equal when only its title or summary changed. <paramref name="Source"/> is
/// what made the change (a page, the video step), null for a write the board only heard of (the concept generator, a delete from the trash).
/// A page listens only to the statuses it lists (<see cref="Concerns"/>).
/// </summary>
public readonly record struct ConceptChange(Guid Id, Guid ProfileId, ConceptStatus? Old, ConceptStatus? New, object? Source)
{
    /// <summary>The concept was deleted for good.</summary>
    public bool Deleted => New is null;

    /// <summary>Whether the concept was in, or went to, one of <paramref name="statuses"/>.</summary>
    public bool Concerns(params ConceptStatus[] statuses)
    {
        ArgumentNullException.ThrowIfNull(statuses);
        return (Old is { } old && Array.IndexOf(statuses, old) >= 0) || (New is { } now && Array.IndexOf(statuses, now) >= 0);
    }
}
