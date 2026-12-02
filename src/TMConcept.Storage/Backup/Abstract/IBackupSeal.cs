using TMConcept.Storage.Crypto;

namespace TMConcept.Storage.Backup;

/// <summary>
/// The sealed file format of a backup (<c>TMCBAK03</c>; 0.1.88, big classes 3: a part of the backup service): sealing the plain content
/// with the backup key, and opening a file with the password into its parts.
/// </summary>
public interface IBackupSeal
{
    /// <summary>The sealed file of <paramref name="plain"/> with <paramref name="backupKey"/>. Internal (0.1.88 review): it takes the backup key.</summary>
    internal byte[] Seal(DerivedKey backupKey, byte[] plain);

    /// <summary>
    /// Opens <paramref name="source"/> with <paramref name="password"/>: another format of this app is refused with
    /// <see cref="BackupRefusedException"/>, a wrong password or a damaged file is a <see cref="SealedBoxException"/>.
    /// </summary>
    internal Task<BackupPayload> OpenAsync(string source, string password, CancellationToken cancellationToken);
}
