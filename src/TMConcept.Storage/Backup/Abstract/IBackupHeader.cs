namespace TMConcept.Storage.Backup;

/// <summary>The sealed header of a backup file: its format, when it was made, what it holds and how much of each.</summary>
public interface IBackupHeader
{
    /// <summary>The file format.</summary>
    int Format { get; }

    /// <summary>When the backup was made (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }

    /// <summary>The parts it holds.</summary>
    BackupContents Contents { get; }

    /// <summary>The copied image files.</summary>
    List<BackupImage> Images { get; }

    /// <summary>The copied document files.</summary>
    List<BackupImage> Documents { get; }

    /// <summary>The number of API keys in it.</summary>
    int KeyCount { get; }

    /// <summary>The number of profiles in it.</summary>
    int ProfileCount { get; }

    /// <summary>The number of concepts in it.</summary>
    int ConceptCount { get; }

    /// <summary>The number of video records in it.</summary>
    int VideoCount { get; }
}
