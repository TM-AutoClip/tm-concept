using Microsoft.EntityFrameworkCore;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IApiKeyStore"/>. A key that is deleted or gets another value loses its model access marks for good (plan 0.1.95,
/// <see cref="IModelAccessStore.ForgetKeyAsync"/>): what the provider said about the old key does not hold for the new one.
/// </summary>
public sealed class ApiKeyStore(ConceptDatabase database, IModelAccessStore access) : IApiKeyStore
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ApiKey>> ListAsync(string? provider, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<IReadOnlyList<ApiKey>>(async db =>
        {
            var list = await (provider is null ? db.ApiKeys : db.ApiKeys.Where(k => k.Provider == provider)).ToListAsync(cancellationToken).ConfigureAwait(false);
            return list.OrderBy(k => k.Provider, StringComparer.Ordinal).ThenBy(k => k.CreatedAtUtc).ToList();
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ApiKey?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<ApiKey?>(async db =>
        {
            return await db.ApiKeys.FirstOrDefaultAsync(k => k.Id == id, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(ApiKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        var changed = await database.WriteAsync(async db =>
        {
            var before = await db.ApiKeys.AsNoTracking().Where(k => k.Id == key.Id).Select(k => k.Secret).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
            await db.UpsertAsync(key, k => k.Id == key.Id, cancellationToken).ConfigureAwait(false);
            return before is not null && !string.Equals(before, key.Secret, StringComparison.Ordinal);
        }, cancellationToken).ConfigureAwait(false);
        database.Writes.Wrote(this);
        if (changed)
        {
            await access.ForgetKeyAsync(key.Id, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await access.ForgetKeyAsync(id, cancellationToken).ConfigureAwait(false);
        await database.WriteAsync(async db =>
        {
            await db.ApiKeys.Where(k => k.Id == id).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
        database.Writes.Wrote(this);
    }

    /// <inheritdoc />
    public async Task MarkOkAsync(Guid id, DateTimeOffset atUtc, CancellationToken cancellationToken)
    {
        await database.WriteAsync(async db =>
        {
            await db.ApiKeys.Where(k => k.Id == id).ExecuteUpdateAsync(s => s.SetProperty(k => k.LastOkAtUtc, atUtc), cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }
}
