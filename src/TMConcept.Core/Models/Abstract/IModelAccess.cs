namespace TMConcept.Core.Models;

/// <summary>
/// The read side of the models a saved key cannot reach (plan 0.1.95): the pickers grey such a model, the resolver does not start a step
/// whose key cannot reach its model. Written by <see cref="IModelAccessStore"/>.
/// </summary>
public interface IModelAccess
{
    /// <summary>
    /// Whether a saved key of <paramref name="model"/>'s provider was told it cannot reach the model (the pickers grey it; read from what the
    /// store holds in memory since its last load or change, so a list never waits for the database).
    /// </summary>
    bool IsGreyed(CatalogModel model);

    /// <summary>Whether the saved key <paramref name="keyId"/> was told it cannot reach <paramref name="model"/> (read from the database).</summary>
    Task<bool> BlocksAsync(Guid keyId, CatalogModel model, CancellationToken cancellationToken);

    /// <summary>
    /// The marks changed (one written, or a key's marks deleted; raised on the thread of the write): a page that keeps its model bar reads it
    /// again at its next visit, also when the mark was made while the page was shown (group audit "sağlayıcılar").
    /// </summary>
    event EventHandler? Changed;
}
