namespace TMConcept.Core.Deletion;

/// <summary>Deletes video versions for good (<see cref="VideoDeletion"/>): files first, each record after its files.</summary>
public interface IVideoDeletion : IOwnerDeletion<IReadOnlyCollection<Guid>>;
