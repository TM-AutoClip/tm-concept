using System.Text.Json;
using TMConcept.Core.Speech;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="IAccountVoiceCache"/> in the settings table (no schema change): one row per provider, <c>voices.&lt;provider&gt;</c>, with the
/// last list read from the account as JSON. It travels with the settings in a backup (voice ids and names, no key).
/// </summary>
public sealed class AccountVoiceCache(ConceptDatabase database) : SettingDocumentStoreBase(database), IAccountVoiceCache
{
    /// <summary>Settings key prefix of the lists.</summary>
    public const string Prefix = SettingKeys.AccountVoicesPrefix;

    /// <inheritdoc />
    /// <remarks>The lists are read again from the account in the background after every picker load: not a change of the user's settings.</remarks>
    protected override bool AnnouncesWrites => false;

    /// <inheritdoc />
    public async Task<IReadOnlyList<AccountVoice>?> GetAsync(string provider, CancellationToken cancellationToken)
    {
        var name = Prefix + provider;
        return await Database.ReadAsync<IReadOnlyList<AccountVoice>?>(async db =>
        {
            try
            {
                return await ReadAsync(db, name, StorageJsonContext.Default.ListAccountVoice, cancellationToken).ConfigureAwait(false);
            }
            catch (JsonException)
            {
                // Only a cache: a damaged list is read again from the account.
                return null;
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task SaveAsync(string provider, IReadOnlyList<AccountVoice> voices, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(voices);
        return SaveAsync(Prefix + provider, voices.ToList(), StorageJsonContext.Default.ListAccountVoice, cancellationToken);
    }
}
