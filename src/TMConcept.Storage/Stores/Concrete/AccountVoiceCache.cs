using TMConcept.Core.Speech;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IAccountVoiceCache"/> in the settings table: one row per provider, <c>voices.&lt;provider&gt;</c> (0.1.47), with the last list
/// read from the account. It travels with the settings in a backup (voice ids and names, no key).
/// </summary>
public sealed class AccountVoiceCache(ConceptDatabase database) : AccountListCacheBase(database), IAccountVoiceCache
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<AccountVoice>?> GetAsync(string provider, CancellationToken cancellationToken) =>
        await ListAsync(SettingKeys.AccountVoicesPrefix + provider, StorageJsonContext.Default.ListAccountVoice, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task SaveAsync(string provider, IReadOnlyList<AccountVoice> voices, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(voices);
        return SaveAsync(SettingKeys.AccountVoicesPrefix + provider, voices.ToList(), StorageJsonContext.Default.ListAccountVoice, cancellationToken);
    }
}
