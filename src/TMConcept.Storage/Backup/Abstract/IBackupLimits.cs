namespace TMConcept.Storage.Backup;

/// <summary>
/// The limits of one backup file, fixed when the container is built (0.1.88 review: the document limit was a settable member of the public
/// creator contract). The app registers <see cref="BackupLimits.Default"/>; tests build the creator with smaller ones.
/// </summary>
public interface IBackupLimits
{
    /// <summary>The most bytes of document copies one backup carries (<see cref="BackupRules.DocumentBytesMax"/> in the app).</summary>
    long DocumentBytesMax { get; }
}
