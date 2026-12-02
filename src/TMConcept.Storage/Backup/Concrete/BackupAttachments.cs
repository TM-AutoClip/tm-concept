using System.Globalization;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;

namespace TMConcept.Storage.Backup;

/// <summary>
/// The channel photos and the document copies of a backup (0.1.88, big classes 3: moved unchanged out of <see cref="BackupService"/>). A file
/// written back never overwrites or deletes a different file already at its path: that one is moved aside.
/// </summary>
public sealed class BackupAttachments(IAppPaths paths, TimeProvider clock, ILogger<BackupAttachments> logger) : IBackupAttachments
{
    /// <summary>The folder of the documents' copies (the same as the documents library's).</summary>
    private string DocumentsFolder => Path.Combine(paths.DataDirectory, "documents");

    /// <inheritdoc />
    public async Task<byte[]?> ReadImageAsync(string stored, CancellationToken cancellationToken)
    {
        try
        {
            var file = LibraryPaths.Resolve(paths.LibraryDirectory, stored);
            if (File.Exists(file))
            {
                return await File.ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false);
            }

            logger.LogWarning("A channel photo file is missing; the backup holds its record without the file");
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "A channel photo could not be read for the backup; it holds its record without the file");
        }

        return null;
    }

    /// <inheritdoc />
    public long DocumentSize(string stored)
    {
        try
        {
            var file = new FileInfo(LibraryPaths.Resolve(DocumentsFolder, stored));
            return file.Exists ? file.Length : 0;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The size of a document's copy could not be read for the backup");
            return 0;
        }
    }

    /// <inheritdoc />
    public async Task<byte[]?> ReadDocumentAsync(string stored, CancellationToken cancellationToken)
    {
        try
        {
            var file = LibraryPaths.Resolve(DocumentsFolder, stored);
            if (File.Exists(file))
            {
                return await File.ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false);
            }

            logger.LogWarning("A document's copy is missing; the backup holds its record and passages without the file");
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "A document's copy could not be read for the backup; it holds its record and passages without the file");
        }

        return null;
    }

    /// <inheritdoc />
    async Task<int> IBackupAttachments.RestoreDocumentsAsync(BackupPayload payload, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(payload);
        var written = 0;
        var at = checked((int)payload.Header.Images.Sum(i => i.Length));
        foreach (var document in payload.Header.Documents)
        {
            var bytes = payload.Images.Slice(at, checked((int)document.Length)).ToArray();
            at += bytes.Length;
            try
            {
                if (!string.Equals(Convert.ToHexStringLower(SHA256.HashData(bytes)), document.Sha256, StringComparison.Ordinal))
                {
                    logger.LogWarning("A document copy in the backup does not match its checksum; it is not restored");
                    continue;
                }

                var target = LibraryPaths.Resolve(DocumentsFolder, document.Path);
                if (File.Exists(target))
                {
                    File.Move(target, target + ".before-restore-" + clock.GetUtcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                await File.WriteAllBytesAsync(target, bytes, cancellationToken).ConfigureAwait(false);
                written++;
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "A document copy of the backup could not be written back");
            }
        }

        return written;
    }

    /// <inheritdoc />
    async Task<int> IBackupAttachments.RestoreImagesAsync(BackupPayload payload, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(payload);
        var written = 0;
        var at = 0;
        foreach (var image in payload.Header.Images)
        {
            var bytes = payload.Images.Slice(at, checked((int)image.Length)).ToArray();
            at += bytes.Length;
            try
            {
                if (!string.Equals(Convert.ToHexStringLower(SHA256.HashData(bytes)), image.Sha256, StringComparison.Ordinal))
                {
                    logger.LogWarning("A channel photo in the backup does not match its checksum; it is not restored");
                    continue;
                }

                var target = LibraryPaths.Resolve(paths.LibraryDirectory, image.Path);
                if (File.Exists(target))
                {
                    var existing = await File.ReadAllBytesAsync(target, cancellationToken).ConfigureAwait(false);
                    if (string.Equals(Convert.ToHexStringLower(SHA256.HashData(existing)), image.Sha256, StringComparison.Ordinal))
                    {
                        written++;
                        continue;
                    }

                    File.Move(target, target + ".before-restore-" + clock.GetUtcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                await File.WriteAllBytesAsync(target, bytes, cancellationToken).ConfigureAwait(false);
                written++;
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "A channel photo of the backup could not be written back");
            }
        }

        return written;
    }
}
