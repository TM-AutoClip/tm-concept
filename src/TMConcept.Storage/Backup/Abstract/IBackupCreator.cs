namespace TMConcept.Storage.Backup;

/// <summary>Writing a backup file of the open database (0.1.88, big classes 3: a part of the backup service).</summary>
public interface IBackupCreator
{
    /// <summary>The most bytes of document copies in one backup (<see cref="BackupRules.DocumentBytesMax"/>; tests set a small one).</summary>
    long DocumentBytesMax { get; set; }

    /// <summary>Writes a backup of the open database with <paramref name="contents"/> to <paramref name="target"/>.</summary>
    Task CreateAsync(string target, BackupContents contents, CancellationToken cancellationToken);
}
