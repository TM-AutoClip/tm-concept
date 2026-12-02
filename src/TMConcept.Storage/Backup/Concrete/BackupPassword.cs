using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Storage.Crypto;

namespace TMConcept.Storage.Backup;

/// <summary>
/// The backup password (0.1.88, big classes 3: moved unchanged out of <see cref="BackupService"/>). The key derived from it is kept only in
/// the encrypted database (never in a backup file), so daily backups need no password. Changing it needs the current one; a forgotten backup
/// password cannot be recovered.
/// </summary>
public sealed class BackupPassword(IBackupSettings settings, KdfParameters kdf, ILogger<BackupPassword> logger) : IBackupPassword
{
    private const string KeySetting = Stores.SettingKeys.BackupKey;

    /// <inheritdoc />
    public async Task<bool> HasPasswordAsync(CancellationToken cancellationToken)
    {
        if (await ReadKeyAsync(cancellationToken).ConfigureAwait(false) is not { } stored)
        {
            return false;
        }

        CryptographicOperations.ZeroMemory(stored.Key);
        return true;
    }

    /// <inheritdoc />
    public async Task SetPasswordAsync(string password, CancellationToken cancellationToken)
    {
        if (!BackupPasswordPolicy.IsAcceptable(password))
        {
            throw new ArgumentException($"The backup password must be at least {BackupPasswordPolicy.MinimumLength} characters.", nameof(password));
        }

        var derived = SealedBox.Derive(password, kdf);
        var record = new BackupKeyRecord
        {
            Salt = Convert.ToBase64String(derived.Salt),
            MemoryKiB = derived.Kdf.MemoryKiB,
            Iterations = derived.Kdf.Iterations,
            Parallelism = derived.Kdf.Parallelism,
            Key = Convert.ToBase64String(derived.Key),
        };
        CryptographicOperations.ZeroMemory(derived.Key);
        await settings.WriteAsync(KeySetting, JsonSerializer.Serialize(record, StorageJsonContext.Default.BackupKeyRecord), cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Backup password set");
    }

    /// <inheritdoc />
    public async Task<bool> VerifyPasswordAsync(string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(password);
        if (await ReadKeyAsync(cancellationToken).ConfigureAwait(false) is not { } stored)
        {
            return false;
        }

        var candidate = SealedBox.Derive(password, stored.Salt, stored.Kdf);
        try
        {
            return CryptographicOperations.FixedTimeEquals(candidate, stored.Key);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(candidate);
            CryptographicOperations.ZeroMemory(stored.Key);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// A wrong current password is logged as a warning without any password, so a person at an unlocked computer cannot take the backups over.
    /// Later backups open with the new password, older files with the old one.
    /// </remarks>
    public async Task<bool> ChangePasswordAsync(string current, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (!await VerifyPasswordAsync(current, cancellationToken).ConfigureAwait(false))
        {
            logger.LogWarning("Backup password change refused: the current password was wrong");
            return false;
        }

        await SetPasswordAsync(password, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Backup password changed");
        return true;
    }

    /// <inheritdoc />
    Task<DerivedKey?> IBackupPassword.LoadKeyAsync(CancellationToken cancellationToken) => ReadKeyAsync(cancellationToken);

    /// <summary>The stored key (internal to this class and, through the interface, to the backup parts of Storage).</summary>
    private async Task<DerivedKey?> ReadKeyAsync(CancellationToken cancellationToken)
    {
        var value = await settings.ReadAsync(KeySetting, cancellationToken).ConfigureAwait(false);
        if (value is null)
        {
            return null;
        }

        var record = JsonSerializer.Deserialize(value, StorageJsonContext.Default.BackupKeyRecord)
            ?? throw new InvalidDataException("The stored backup key is damaged.");
        return new DerivedKey(Convert.FromBase64String(record.Salt), new KdfParameters(record.MemoryKiB, record.Iterations, record.Parallelism),
            Convert.FromBase64String(record.Key));
    }
}
