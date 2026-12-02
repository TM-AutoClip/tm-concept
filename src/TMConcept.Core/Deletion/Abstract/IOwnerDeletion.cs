namespace TMConcept.Core.Deletion;

/// <summary>
/// Deleting something the user made, for good, with everything it generated (0.1.28; code layout 3: the three deletes share one contract,
/// <see cref="OwnerDeletionBase{TOwner}"/>): what it would take, then the delete. <typeparamref name="TOwner"/> names what is deleted (a set of
/// concept or video ids, or one profile id).
/// </summary>
public interface IOwnerDeletion<in TOwner>
{
    /// <summary>What deleting <paramref name="owner"/> takes: the counts and the bytes on disk.</summary>
    Task<DeletionPlan> PlanAsync(TOwner owner, CancellationToken cancellationToken);

    /// <summary>Deletes <paramref name="owner"/> (files first, each record after its files).</summary>
    Task<DeletionResult> DeleteAsync(TOwner owner, CancellationToken cancellationToken);
}
