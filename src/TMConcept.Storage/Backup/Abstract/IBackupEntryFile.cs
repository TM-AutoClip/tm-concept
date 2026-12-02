namespace TMConcept.Storage.Backup;

/// <summary>A file copied into a backup (an image, a document): where it goes back, its length and its SHA-256.</summary>
public interface IBackupEntryFile
{
    /// <summary>Its path under the data folder.</summary>
    string Path { get; }

    /// <summary>Its length in bytes.</summary>
    long Length { get; }

    /// <summary>Its SHA-256 (hex), checked when it is restored.</summary>
    string Sha256 { get; }
}
