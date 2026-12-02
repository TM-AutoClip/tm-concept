namespace TMConcept.Storage.Backup;

/// <summary>A backup file in the backup folder.</summary>
public interface IBackupFile
{
    /// <summary>Its full path.</summary>
    string Path { get; }

    /// <summary>When it was made (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }

    /// <summary>Its size in bytes.</summary>
    long SizeBytes { get; }
}
