namespace TMConcept.Core.Deletion;

/// <summary>
/// Deletes a profile for good (<see cref="ProfileDeletion"/>) with its concepts, videos and documents; <see cref="DeletionResult.Deleted"/> is 1
/// when the profile went.
/// </summary>
public interface IProfileDeletion : IOwnerDeletion<Guid>;
