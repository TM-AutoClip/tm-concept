namespace TMConcept.Storage.Backup;

/// <summary>
/// The files a backup carries beside the database copy: the channel photos and the app's copies of the documents (0.1.88, big classes 3: a
/// part of the backup service).
/// </summary>
public interface IBackupAttachments
{
    /// <summary>A channel photo of the library (by its stored path); null when it is missing or cannot be read (logged).</summary>
    Task<byte[]?> ReadImageAsync(string stored, CancellationToken cancellationToken);

    /// <summary>The size of a document's copy (0 when it is missing or cannot be read; the read then says why).</summary>
    long DocumentSize(string stored);

    /// <summary>A document's copy (by its stored path); null when it is missing or cannot be read (logged).</summary>
    Task<byte[]?> ReadDocumentAsync(string stored, CancellationToken cancellationToken);

    /// <summary>Writes the channel photos of <paramref name="payload"/> back; returns how many are in place.</summary>
    internal Task<int> RestoreImagesAsync(BackupPayload payload, CancellationToken cancellationToken);

    /// <summary>Writes the document copies of <paramref name="payload"/> back (after the images); returns how many were written.</summary>
    internal Task<int> RestoreDocumentsAsync(BackupPayload payload, CancellationToken cancellationToken);
}
