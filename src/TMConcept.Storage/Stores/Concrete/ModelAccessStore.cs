using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IModelAccessStore"/> over the table <c>model_access</c> (plan 0.1.95, written through EF Core). The saved key of a call is
/// found by its value among the provider's keys in the encrypted database; the value itself is never stored here or logged. Takes the
/// stores' contract over the database (<see cref="IStoreDatabase"/>, internal constructor registered by the storage module). A written or
/// deleted mark is told to the pages (<see cref="IStoreDatabase.Writes"/>) so their model bars are read again.
/// </summary>
public sealed class ModelAccessStore : ModelAccessStoreBase
{
    private readonly IStoreDatabase _database;

    /// <summary>Over <paramref name="database"/>.</summary>
    internal ModelAccessStore(IStoreDatabase database, TimeProvider clock, ILogger<ModelAccessStore> logger)
        : base(clock, logger)
    {
        ArgumentNullException.ThrowIfNull(database);
        _database = database;
    }

    /// <inheritdoc />
    protected override async Task<IReadOnlyList<ModelAccessMark>> ReadAllAsync(CancellationToken cancellationToken) =>
        await _database.ReadAsync<IReadOnlyList<ModelAccessMark>>(async db =>
            await db.ModelAccess.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    protected override async Task<Guid?> KeyOfAsync(string provider, string apiKey, CancellationToken cancellationToken) =>
        await _database.ReadAsync<Guid?>(async db =>
        {
            var keys = await db.ApiKeys.AsNoTracking().Where(k => k.Provider == provider).ToListAsync(cancellationToken).ConfigureAwait(false);
            return keys.FirstOrDefault(k => string.Equals(k.Secret, apiKey, StringComparison.Ordinal))?.Id;
        }, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    protected override async Task<bool> ExistsAsync(Guid keyId, string provider, string modelId, CancellationToken cancellationToken) =>
        await _database.ReadAsync(async db =>
            await db.ModelAccess.AnyAsync(a => a.KeyId == keyId && a.Provider == provider && a.ModelId == modelId, cancellationToken).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    protected override async Task WriteAsync(ModelAccessMark mark, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(mark);
        await _database.WriteAsync(async db =>
        {
            await db.UpsertAsync(mark, a => a.KeyId == mark.KeyId && a.Provider == mark.Provider && a.ModelId == mark.ModelId, cancellationToken)
                .ConfigureAwait(false);
            return true;
        }, cancellationToken).ConfigureAwait(false);

        // Group audit "sağlayıcılar": the pages keep their model bars until settings change; a new mark is such a change, so the greyed model
        // shows the next time a page with a model bar is shown (before, only after the profile changed or the app started again).
        _database.Writes.Wrote(this);
    }

    /// <inheritdoc />
    protected override async Task<int> DeleteKeyAsync(Guid keyId, CancellationToken cancellationToken)
    {
        var removed = await _database.WriteAsync(async db =>
            await db.ModelAccess.Where(a => a.KeyId == keyId).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
        if (removed > 0)
        {
            _database.Writes.Wrote(this);
        }

        return removed;
    }
}
