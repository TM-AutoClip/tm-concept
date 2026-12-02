namespace TMConcept.Storage.Backup;

/// <summary>The check of a backup's database copy before anything is installed (0.1.88, big classes 3: a part of the backup service).</summary>
public interface IBackupVerifier
{
    /// <summary>
    /// Opens the temporary copy <paramref name="file"/> with <paramref name="dek"/>, brings it to this version's schema and reads one row of
    /// every table; a copy this version cannot use is refused (<see cref="BackupRefusedException"/>), one that does not open is damaged
    /// (<see cref="Crypto.SealedBoxException"/>).
    /// </summary>
    Task VerifyAsync(string file, byte[] dek, CancellationToken cancellationToken);
}
