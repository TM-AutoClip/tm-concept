using TMConcept.Storage.Keys;

namespace TMConcept.Storage.Backup;

/// <summary>Reading and restoring a backup file (0.1.88, big classes 3: a part of the backup service).</summary>
public interface IBackupRestorer
{
    /// <summary>What a backup holds, without restoring anything; <paramref name="progress"/> hears the opening and the check.</summary>
    Task<RestoreReport> InspectAsync(string source, string password, IProgress<RestoreStage>? progress, CancellationToken cancellationToken);

    /// <summary>Restores a backup into this computer's data folder (only before a database exists); <paramref name="progress"/> hears each stage.</summary>
    Task<RestoreReport> RestoreAsync(string source, string password, IKeyProtector protector, IProgress<RestoreStage>? progress,
        CancellationToken cancellationToken);
}
