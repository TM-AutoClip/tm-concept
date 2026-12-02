namespace TMConcept.Storage.Backup;

/// <summary>
/// The backup folder and the temporary copies of a backup or a restore (0.1.88, big classes 3: a part of the backup service).
/// </summary>
public interface IBackupFolder
{
    /// <summary>The backups in the backup folder, newest first.</summary>
    IReadOnlyList<BackupFile> List();

    /// <summary>Keeps the newest <see cref="BackupRules.Keep"/> files of one kind (daily, Back up now, or before a change).</summary>
    void Prune(string prefix);

    /// <summary>A new temporary file in the data folder for an encrypted database copy.</summary>
    string TemporaryFile();

    /// <summary>Deletes a temporary copy (its connection pool released first); a file still held is logged.</summary>
    void Delete(string file, string passphrase);
}
