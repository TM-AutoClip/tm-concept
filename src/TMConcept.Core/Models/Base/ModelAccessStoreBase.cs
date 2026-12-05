using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;

namespace TMConcept.Core.Models;

/// <summary>
/// The common part of <see cref="IModelAccessStore"/>: the marks in memory for the pickers (replaced in one step after every change, so a
/// list never reads a half-made set), finding the saved key of a call by its value, and the log lines. A subclass reads and writes the table.
/// </summary>
public abstract class ModelAccessStoreBase(TimeProvider clock, ILogger logger) : IModelAccessStore
{
    private volatile IReadOnlyList<ModelAccessMark> _marks = [];

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool IsGreyed(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return _marks.Any(m => m.Provider == model.Provider && m.ModelId == model.Id);
    }

    /// <inheritdoc />
    public Task<bool> BlocksAsync(Guid keyId, CatalogModel model, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        return ExistsAsync(keyId, model.Provider, model.Id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task LoadAsync(CancellationToken cancellationToken) => _marks = await ReadAllAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public async Task MarkAsync(CatalogModel model, string apiKey, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (string.IsNullOrEmpty(apiKey) || await KeyOfAsync(model.Provider, apiKey, cancellationToken).ConfigureAwait(false) is not { } keyId)
        {
            // The provider's own error reaches the user in their language through the caller (models.no_access): the activity panel does not
            // get this English line too (group audit "sağlayıcılar").
            logger.LogWarning(LogEvents.OnScreen, "{Provider} cannot reach {Model} with this account; the call was not made with a saved key, so nothing is marked",
                model.Provider, model.Id);
            return;
        }

        await WriteAsync(new ModelAccessMark { KeyId = keyId, Provider = model.Provider, ModelId = model.Id, MarkedAtUtc = clock.GetUtcNow() },
            cancellationToken).ConfigureAwait(false);
        _marks = await ReadAllAsync(cancellationToken).ConfigureAwait(false);
        Changed?.Invoke(this, EventArgs.Empty);
        logger.LogWarning(LogEvents.OnScreen, "{Provider} said {Model} is not found for this account: the model is greyed for that key until the key changes",
            model.Provider, model.Id);
    }

    /// <inheritdoc />
    public async Task ForgetKeyAsync(Guid keyId, CancellationToken cancellationToken)
    {
        var removed = await DeleteKeyAsync(keyId, cancellationToken).ConfigureAwait(false);
        _marks = await ReadAllAsync(cancellationToken).ConfigureAwait(false);
        if (removed > 0)
        {
            Changed?.Invoke(this, EventArgs.Empty);
            logger.LogInformation("A key was deleted or changed: {Count} model access mark(s) of it deleted", removed);
        }
    }

    /// <summary>Every mark.</summary>
    protected abstract Task<IReadOnlyList<ModelAccessMark>> ReadAllAsync(CancellationToken cancellationToken);

    /// <summary>The id of the saved key of <paramref name="provider"/> whose value is <paramref name="apiKey"/>; null when there is none.</summary>
    protected abstract Task<Guid?> KeyOfAsync(string provider, string apiKey, CancellationToken cancellationToken);

    /// <summary>Whether the mark exists.</summary>
    protected abstract Task<bool> ExistsAsync(Guid keyId, string provider, string modelId, CancellationToken cancellationToken);

    /// <summary>Adds or replaces <paramref name="mark"/>.</summary>
    protected abstract Task WriteAsync(ModelAccessMark mark, CancellationToken cancellationToken);

    /// <summary>Deletes every mark of <paramref name="keyId"/>; returns how many.</summary>
    protected abstract Task<int> DeleteKeyAsync(Guid keyId, CancellationToken cancellationToken);
}
