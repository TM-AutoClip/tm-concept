namespace TMConcept.Core.Models;

/// <summary>
/// Keeps the models a saved key cannot reach (<see cref="ModelAccessMark"/>, table <c>model_access</c>, plan 0.1.95). A mark is written when
/// a provider answers 404 "not found for account" for a call made with a saved key (a sign-in has no key row: nothing is marked), and goes
/// when its key is deleted or gets another value (<see cref="ForgetKeyAsync"/>, called by the key store).
/// </summary>
public interface IModelAccessStore : IModelAccess
{
    /// <summary>Reads the marks into memory (once after unlock; <see cref="IModelAccess.IsGreyed"/> reads them from there).</summary>
    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Marks <paramref name="model"/> as out of reach for the saved key whose value is <paramref name="apiKey"/>; nothing when no saved key of
    /// the model's provider has that value (a sign-in).
    /// </summary>
    Task MarkAsync(CatalogModel model, string apiKey, CancellationToken cancellationToken);

    /// <summary>Deletes every mark of the key <paramref name="keyId"/> (it was deleted or its value changed) for good.</summary>
    Task ForgetKeyAsync(Guid keyId, CancellationToken cancellationToken);
}
