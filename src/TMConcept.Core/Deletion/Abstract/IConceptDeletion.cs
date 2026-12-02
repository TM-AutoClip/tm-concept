namespace TMConcept.Core.Deletion;

/// <summary>
/// Deletes trashed concepts for good (<see cref="ConceptDeletion"/>): <see cref="IOwnerDeletion{TOwner}.DeleteAsync"/> counts the concepts in
/// <see cref="DeletionResult.Deleted"/>; a concept that is not in the trash is never touched.
/// </summary>
public interface IConceptDeletion : IOwnerDeletion<IReadOnlyCollection<Guid>>;
