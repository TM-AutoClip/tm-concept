namespace TMConcept.Storage.Backup;

/// <summary>
/// The header inside a format 03 backup (encrypted with the rest): what was included, how long the database copy is, the image files that
/// follow it, and the counts shown before a restore.
/// </summary>
public sealed class BackupHeader : IBackupHeader
{
    /// <summary>Format version (3).</summary>
    public int Format { get; set; } = 3;

    /// <summary>When the backup was written (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }

    /// <summary>What is in.</summary>
    public BackupContents Contents { get; set; } = new();

    /// <summary>Length of the encrypted database copy.</summary>
    public long DatabaseLength { get; set; }

    /// <summary>The channel photo files after the database, in order.</summary>
    public List<BackupImage> Images { get; set; } = [];

    /// <summary>
    /// The copies of the profiles' documents after the image files, in order (0.1.21; paths relative to the documents folder). A backup of an
    /// earlier version has none.
    /// </summary>
    public List<BackupImage> Documents { get; set; } = [];

    /// <summary>Document copies left out because the backup reached <see cref="BackupRules.DocumentBytesMax"/> (their records and passages are in).</summary>
    public int DocumentsLeftOut { get; set; }

    /// <summary>API keys in the copy.</summary>
    public int KeyCount { get; set; }

    /// <summary>Profiles in the copy.</summary>
    public int ProfileCount { get; set; }

    /// <summary>Concepts in the copy (the trash too).</summary>
    public int ConceptCount { get; set; }

    /// <summary>Video records in the copy.</summary>
    public int VideoCount { get; set; }
}
