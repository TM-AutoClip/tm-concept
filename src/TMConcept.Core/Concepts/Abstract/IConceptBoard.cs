namespace TMConcept.Core.Concepts;

/// <summary>
/// The concepts of the profiles as every page shows them (0.1.82, slowness 2, B3b; the developer: the screen first, the write right behind
/// it, no delayed or periodic write). A profile's list is read from the store once; a change made through the board is in memory and told
/// to the pages at once (<see cref="Changed"/>, one <see cref="ConceptChange"/> per concept) and written through <see cref="IConceptStore"/>
/// right away; a failed write puts the concepts back (told again) and throws. Writes made elsewhere (new concepts, a permanent delete, a saved
/// edit, a deleted profile) reach the board through <see cref="IConceptWriteNotice"/>. Every page gets the same <see cref="Concept"/> objects.
/// </summary>
public interface IConceptBoard
{
    /// <summary>A concept changed; the sender is <see cref="ConceptChange.Source"/> (the board for a write it only heard of). Raised on the thread of the change.</summary>
    event EventHandler<ConceptChange>? Changed;

    /// <summary>The profile's concepts with the given statuses, newest first (the first call reads the profile's list; later calls read memory). The list is read
    /// without the text; a concept carries its text once the store or a page gave it (the detail panel's read, a saved edit, a new concept).</summary>
    Task<IReadOnlyList<Concept>> ListAsync(Guid profileId, IReadOnlyCollection<ConceptStatus> statuses, CancellationToken cancellationToken);

    /// <summary>How many concepts of the profile have <paramref name="status"/> (memory once the profile was read, else one count in the store).</summary>
    Task<int> CountAsync(Guid profileId, ConceptStatus status, CancellationToken cancellationToken);

    /// <summary>
    /// Shows <paramref name="status"/> for <paramref name="ids"/> at once without writing it (the approval shows first and writes right
    /// behind, <see cref="WriteAsync"/>; <see cref="Undo"/> when showing it failed).
    /// </summary>
    ConceptEdit Apply(IReadOnlyCollection<Guid> ids, ConceptStatus status, object source);

    /// <summary>Writes an applied change; a failed write puts the concepts back (told to the pages) and throws.</summary>
    Task WriteAsync(ConceptEdit edit, CancellationToken cancellationToken);

    /// <summary>Puts an applied change that was never written back (told to the pages).</summary>
    void Undo(ConceptEdit edit);

    /// <summary><see cref="Apply"/> and <see cref="WriteAsync"/> in one: approve, take back, queue, produced, restore from the trash.</summary>
    Task SetStatusAsync(IReadOnlyCollection<Guid> ids, ConceptStatus status, object source, CancellationToken cancellationToken);

    /// <summary>Moves concepts to the trash with a reason: shown at once, written right behind (put back and thrown when it fails).</summary>
    Task TrashAsync(IReadOnlyCollection<Guid> ids, TrashReason reason, object source, CancellationToken cancellationToken);
}
