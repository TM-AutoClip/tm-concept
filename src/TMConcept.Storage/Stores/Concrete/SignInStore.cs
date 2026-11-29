using TMConcept.Core.Keys;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// <see cref="ISignInStore"/> in the settings table (no table of its own, so no schema change): one row per provider,
/// <c>sign-in.&lt;provider&gt;</c>, holding the <see cref="SignInRecord"/> as JSON. It is a key: a backup holds it only when the API keys
/// are ticked (<see cref="SettingKeys"/> names it a key, <see cref="Backup.BackupService"/> removes the rows starting with <see cref="Prefix"/>
/// otherwise), like the tokens of the local servers.
/// </summary>
public sealed class SignInStore(ConceptDatabase database) : SettingDocumentStoreBase(database), ISignInStore
{
    /// <summary>Settings key prefix of the sign-ins.</summary>
    public const string Prefix = SettingKeys.SignInPrefix;

    /// <inheritdoc />
    public Task<SignInRecord?> GetAsync(string provider, CancellationToken cancellationToken) =>
        GetAsync(Prefix + provider, StorageJsonContext.Default.SignInRecord, cancellationToken);

    /// <inheritdoc />
    public Task SaveAsync(SignInRecord record, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentException.ThrowIfNullOrEmpty(record.Provider);
        return SaveAsync(Prefix + record.Provider, record, StorageJsonContext.Default.SignInRecord, cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string provider, CancellationToken cancellationToken) => RemoveAsync(Prefix + provider, cancellationToken);
}
