using TMConcept.Storage.Keys;

namespace TMConcept.Storage.Backup;

/// <summary>Backups of the database and the app's files: the backup password, making, listing, inspecting and restoring them.</summary>
public interface IBackupService
{
    /// <summary>Whether a backup password was set.</summary>
    Task<bool> HasPasswordAsync(CancellationToken cancellationToken);

    /// <summary>Sets the first backup password.</summary>
    Task SetPasswordAsync(string password, CancellationToken cancellationToken);

    /// <summary>Whether the password is the backup password.</summary>
    Task<bool> VerifyPasswordAsync(string password, CancellationToken cancellationToken);

    /// <summary>Changes the backup password; false when the current one is wrong.</summary>
    Task<bool> ChangePasswordAsync(string current, string password, CancellationToken cancellationToken);

    /// <summary>When the last automatic backup was made.</summary>
    Task<DateTimeOffset?> LastBackupAsync(CancellationToken cancellationToken);

    /// <summary>When the last backup of any kind was made.</summary>
    Task<DateTimeOffset?> LastAnyBackupAsync(CancellationToken cancellationToken);

    /// <summary>What the automatic backups hold.</summary>
    Task<BackupContents> AutomaticContentsAsync(CancellationToken cancellationToken);

    /// <summary>Saves what the automatic backups hold.</summary>
    Task SaveAutomaticContentsAsync(BackupContents contents, CancellationToken cancellationToken);

    /// <summary>Writes a backup of the chosen contents to a file.</summary>
    Task CreateAsync(string target, BackupContents contents, CancellationToken cancellationToken);

    /// <summary>Writes a backup into the backup folder; returns its path.</summary>
    Task<string> CreateInFolderAsync(BackupContents? contents, CancellationToken cancellationToken);

    /// <summary>A backup before a change; null when none could be made.</summary>
    Task<string?> CreateBeforeChangeAsync(string reason, CancellationToken cancellationToken);

    /// <summary>The daily backup at the first start of the day; null when none was due.</summary>
    Task<string?> RunDailyAsync(CancellationToken cancellationToken);

    /// <summary>The backup files in the backup folder.</summary>
    IReadOnlyList<BackupFile> List();

    /// <summary>What a backup file holds.</summary>
    Task<RestoreReport> InspectAsync(string source, string password, CancellationToken cancellationToken);

    /// <summary>What a backup file holds, with its stages.</summary>
    Task<RestoreReport> InspectAsync(string source, string password, IProgress<RestoreStage>? progress, CancellationToken cancellationToken);

    /// <summary>Restores a backup file (only while there is no database).</summary>
    Task<RestoreReport> RestoreAsync(string source, string password, IKeyProtector protector, CancellationToken cancellationToken);

    /// <summary>Restores a backup file, with its stages.</summary>
    Task<RestoreReport> RestoreAsync(string source, string password, IKeyProtector protector, IProgress<RestoreStage>? progress,
        CancellationToken cancellationToken);
}
