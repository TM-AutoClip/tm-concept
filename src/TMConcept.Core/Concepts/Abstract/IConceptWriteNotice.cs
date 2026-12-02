namespace TMConcept.Core.Concepts;

/// <summary>
/// Tells what the concept store wrote (0.1.82): the concept board keeps its memory right also for writes it did not make itself (the
/// concept generator's new concepts, a permanent delete, a saved edit). One per database; raised on the thread of the write (usually the
/// thread pool) after the write ended without an error.
/// </summary>
public interface IConceptWriteNotice
{
    /// <summary>New concepts were added (with their numbers).</summary>
    event EventHandler<IReadOnlyList<Concept>>? Added;

    /// <summary>A status was set (also the trash).</summary>
    event EventHandler<ConceptStatusWrite>? StatusWritten;

    /// <summary>A concept's text (and maybe its title and summary) was written.</summary>
    event EventHandler<ConceptTextWrite>? TextWritten;

    /// <summary>Trashed concepts among these ids were deleted for good.</summary>
    event EventHandler<IReadOnlyCollection<Guid>>? Deleted;

    /// <summary>A profile was deleted with its concepts (0.1.82 review: the board drops them from memory).</summary>
    event EventHandler<Guid>? ProfileDeleted;

    /// <summary>Called by the store after <see cref="Added"/>'s write.</summary>
    void WroteAdded(IReadOnlyList<Concept> concepts);

    /// <summary>Called by the store after a status write.</summary>
    void WroteStatus(ConceptStatusWrite write);

    /// <summary>Called by the store after a text write.</summary>
    void WroteText(ConceptTextWrite write);

    /// <summary>Called by the store after a permanent delete.</summary>
    void WroteDeleted(IReadOnlyCollection<Guid> ids);

    /// <summary>Called by the profile store after a profile was deleted.</summary>
    void WroteProfileDeleted(Guid profileId);
}
