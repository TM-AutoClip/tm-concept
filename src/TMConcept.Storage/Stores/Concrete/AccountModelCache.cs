using TMConcept.Core.Models;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IAccountModelCache"/> in the settings table: one row per provider, <c>account-models.&lt;provider&gt;</c> (plan 0.1.96), with
/// the ids of the models the key could call when it was last read. It travels with the settings in a backup (ids only, no key).
/// </summary>
public sealed class AccountModelCache(ConceptDatabase database) : AccountListCacheBase(database), IAccountModelCache
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<string>?> GetAsync(string provider, CancellationToken cancellationToken) =>
        await ListAsync(SettingKeys.AccountModelsPrefix + provider, StorageJsonContext.Default.ListString, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task SaveAsync(string provider, IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        return SaveAsync(SettingKeys.AccountModelsPrefix + provider, ids.ToList(), StorageJsonContext.Default.ListString, cancellationToken);
    }
}
