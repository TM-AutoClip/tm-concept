using TMConcept.Storage.Crypto;

namespace TMConcept.Storage.Backup;

/// <summary>The backup password (0.1.88, big classes 3: a part of the backup service). The derived key is kept only in the encrypted database.</summary>
public interface IBackupPassword
{
    /// <summary>Whether a backup password was set.</summary>
    Task<bool> HasPasswordAsync(CancellationToken cancellationToken);

    /// <summary>Sets the backup password (first start, restore); a change goes through <see cref="ChangePasswordAsync"/>.</summary>
    Task SetPasswordAsync(string password, CancellationToken cancellationToken);

    /// <summary>Whether <paramref name="password"/> is the current backup password (false when none is set).</summary>
    Task<bool> VerifyPasswordAsync(string password, CancellationToken cancellationToken);

    /// <summary>Changes the backup password; refused (false) when <paramref name="current"/> is not the current one.</summary>
    Task<bool> ChangePasswordAsync(string current, string password, CancellationToken cancellationToken);

    /// <summary>
    /// The key derived from the backup password; null when none is set. The caller clears it after use. Internal (0.1.88 review): the key
    /// opens every backup file without the password, so only the backup parts of this assembly (the creator) read it; outside Storage the
    /// password is only set, checked and changed.
    /// </summary>
    internal Task<DerivedKey?> LoadKeyAsync(CancellationToken cancellationToken);
}
