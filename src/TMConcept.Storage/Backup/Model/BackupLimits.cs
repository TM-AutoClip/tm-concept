namespace TMConcept.Storage.Backup;

/// <summary>The limits of one backup file (<see cref="IBackupLimits"/>).</summary>
/// <param name="DocumentBytesMax">The most bytes of document copies one backup carries.</param>
public sealed record BackupLimits(long DocumentBytesMax) : IBackupLimits
{
    /// <summary>The app's limits (<see cref="BackupRules.DocumentBytesMax"/>).</summary>
    public static BackupLimits Default { get; } = new(BackupRules.DocumentBytesMax);
}
