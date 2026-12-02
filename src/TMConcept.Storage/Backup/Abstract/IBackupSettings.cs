namespace TMConcept.Storage.Backup;

/// <summary>
/// The backup's own settings rows (0.1.88, big classes 3: a part of the backup service): when the last backups were written and what
/// automatic backups hold. Reading or writing any other row by name (the backup key row of <see cref="IBackupPassword"/>) stays inside
/// this assembly, so a service elsewhere cannot read or overwrite the backup key without the password check.
/// </summary>
public interface IBackupSettings
{
    /// <summary>The value of the setting <paramref name="name"/>; null when it is not set. Internal: only the backup parts read rows by name.</summary>
    internal Task<string?> ReadAsync(string name, CancellationToken cancellationToken);

    /// <summary>Writes the setting <paramref name="name"/>. Internal: only the backup parts write rows by name.</summary>
    internal Task WriteAsync(string name, string value, CancellationToken cancellationToken);

    /// <summary>When the last automatic backup was written; null before the first.</summary>
    Task<DateTimeOffset?> LastBackupAsync(CancellationToken cancellationToken);

    /// <summary>When the last backup of any kind was written; null before the first.</summary>
    Task<DateTimeOffset?> LastAnyBackupAsync(CancellationToken cancellationToken);

    /// <summary>Records that a backup of the kind <paramref name="prefix"/> was written at <paramref name="now"/>.</summary>
    Task MarkWrittenAsync(string prefix, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>What automatic backups hold (<see cref="BackupContents.Automatic"/> until the user saves a choice).</summary>
    Task<BackupContents> AutomaticContentsAsync(CancellationToken cancellationToken);

    /// <summary>Saves what automatic backups hold.</summary>
    Task SaveAutomaticContentsAsync(BackupContents contents, CancellationToken cancellationToken);
}
