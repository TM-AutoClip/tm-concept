using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;

namespace TMConcept.Storage.Backup;

/// <summary>
/// Writing a backup file (0.1.88, big classes 3: moved unchanged out of <see cref="BackupService"/>). The copy is made with SQLite's online
/// backup into a file encrypted with the same key, so no plain data is written to disk at any moment; what was not chosen, the stored backup
/// key and the backup bookkeeping are deleted from the copy before it is sealed (<see cref="IBackupSeal"/>). Videos are never in a backup.
/// The most bytes of document copies come from <see cref="IBackupLimits"/> (0.1.88 review: a settable limit on the public contract let any
/// service change it for every backup of the app; now it is fixed when the container is built, tests build the creator with a small one).
/// </summary>
public sealed class BackupCreator(IAppPaths paths, IDatabaseKey key, IDatabaseWork databaseWork, IBackupPassword password, IBackupAttachments attachments,
    IBackupFolder folder, IBackupSeal seal, IBackupLimits limits, TimeProvider clock, ILogger<BackupCreator> logger) : IBackupCreator
{
    /// <inheritdoc />
    public async Task CreateAsync(string target, BackupContents contents, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(target);
        ArgumentNullException.ThrowIfNull(contents);
        if (!contents.IsValid)
        {
            throw new ArgumentException("Nothing is chosen, or concepts without their profiles.", nameof(contents));
        }

        var backupKey = await password.LoadKeyAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No backup password was set.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(target))!);
        var copy = folder.TemporaryFile();
        var dek = key.Copy();
        byte[]? plain = null;
        var passphrase = key.Passphrase();
        try
        {
            using (var source = new SqliteConnection(ConceptDatabase.ConnectionString(paths.DatabaseFile, passphrase)))
            using (var destination = new SqliteConnection(ConceptDatabase.ConnectionString(copy, passphrase)))
            {
                source.Open();
                destination.Open();
                ConceptDatabase.WaitForLocks(source);
                ConceptDatabase.WaitForLocks(destination);
                source.BackupDatabase(destination);
            }

            var header = new BackupHeader { CreatedAtUtc = clock.GetUtcNow(), Contents = contents };
            var images = new List<byte[]>();
            await using (var db = await ConceptDatabase.OpenAsync(ConceptDatabase.ConnectionString(copy, passphrase), cancellationToken).ConfigureAwait(false))
            {
                await ScrubAsync(db, contents, cancellationToken).ConfigureAwait(false);
                header.KeyCount = await db.ApiKeys.CountAsync(cancellationToken).ConfigureAwait(false);
                header.ProfileCount = await db.Profiles.CountAsync(cancellationToken).ConfigureAwait(false);
                header.ConceptCount = await db.Concepts.CountAsync(cancellationToken).ConfigureAwait(false);
                header.VideoCount = await db.Videos.CountAsync(cancellationToken).ConfigureAwait(false);
                // The channel photos: files in the library folder that the profile rows point at.
                var files = (await db.Profiles.Where(p => p.ChannelPhoto != null).Select(p => p.ChannelPhoto!).ToListAsync(cancellationToken).ConfigureAwait(false))
                    .Distinct(StringComparer.Ordinal);
                foreach (var file in files)
                {
                    if (await attachments.ReadImageAsync(file, cancellationToken).ConfigureAwait(false) is { } bytes)
                    {
                        images.Add(bytes);
                        header.Images.Add(new BackupImage { Path = file, Length = bytes.Length, Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)) });
                    }
                }

                // The app's copies of the documents (the documents folder; the rows are in the copy only when the profiles are), the smallest
                // first, up to DocumentBytesMax: past it the largest are left out with their records and passages kept.
                var stored = (await db.Documents.Select(d => d.StoredFile).ToListAsync(cancellationToken).ConfigureAwait(false)).Where(f => f.Length > 0)
                    .Distinct(StringComparer.Ordinal).Select(f => (File: f, Size: attachments.DocumentSize(f))).OrderBy(d => d.Size).ToList();
                var documentBytes = 0L;
                var leftOut = new List<long>();
                foreach (var (file, size) in stored)
                {
                    if (documentBytes + size > limits.DocumentBytesMax)
                    {
                        leftOut.Add(size);
                        continue;
                    }

                    if (await attachments.ReadDocumentAsync(file, cancellationToken).ConfigureAwait(false) is { } bytes)
                    {
                        documentBytes += bytes.Length;
                        images.Add(bytes);
                        header.Documents.Add(new BackupImage { Path = file, Length = bytes.Length, Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)) });
                    }
                }

                header.DocumentsLeftOut = leftOut.Count;
                if (leftOut.Count > 0)
                {
                    logger.LogWarning("Backup: {Count} document copies ({Megabytes} MB) were left out, the backup holds {Limit} MB of copies at most; their records and passages are in it",
                        leftOut.Count, leftOut.Sum() >> 20, limits.DocumentBytesMax >> 20);
                }
            }

            databaseWork.ReleaseCopy(ConceptDatabase.ConnectionString(copy, passphrase));
            var databaseBytes = await File.ReadAllBytesAsync(copy, cancellationToken).ConfigureAwait(false);
            header.DatabaseLength = databaseBytes.Length;
            var headerBytes = JsonSerializer.SerializeToUtf8Bytes(header, StorageJsonContext.Default.BackupHeader);
            var total = 4L + headerBytes.Length + dek.Length + databaseBytes.Length + images.Sum(i => (long)i.Length);
            if (total > Array.MaxLength)
            {
                throw new InvalidOperationException($"The backup would hold {total >> 20} MB; one backup file holds {Array.MaxLength >> 20} MB at most.");
            }

            plain = new byte[total];
            BinaryPrimitives.WriteInt32LittleEndian(plain, headerBytes.Length);
            var at = 4;
            foreach (var part in new[] { headerBytes, dek, databaseBytes }.Concat(images))
            {
                part.CopyTo(plain, at);
                at += part.Length;
            }

            CryptographicOperations.ZeroMemory(databaseBytes);
            var sealedData = seal.Seal(backupKey, plain);
            var temporary = target + ".tmp";
            await File.WriteAllBytesAsync(temporary, sealedData, cancellationToken).ConfigureAwait(false);
            File.Move(temporary, target, overwrite: true);
            logger.LogInformation("Backup written ({Kilobytes} KB; holds {Contents}; {Images} channel photos, {Documents} document copies)", sealedData.Length / 1024,
                contents, header.Images.Count, header.Documents.Count);
        }
        finally
        {
            if (plain is not null)
            {
                CryptographicOperations.ZeroMemory(plain);
            }

            CryptographicOperations.ZeroMemory(dek);
            CryptographicOperations.ZeroMemory(backupKey.Key);
            folder.Delete(copy, passphrase);
        }
    }

    /// <summary>
    /// Removes from the copy what was not chosen, and always the stored backup key and the backup bookkeeping, in one transaction. Secure
    /// delete (SQLite3 Multiple Ciphers is built with it; checked whenever a file comes in) overwrites the removed rows and the pages they
    /// free with zeros, so the sealed copy holds nothing of them (DeletedDataTests). The copy is not compacted: VACUUM is SQL with no EF Core
    /// counterpart, so the zeroed pages stay in it (open decision, release notes 0.1.7).
    /// </summary>
    private static async Task ScrubAsync(ConceptDbContext db, BackupContents contents, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        // The settings rows of a part this copy does not hold: always the backup's bookkeeping, and without the keys everything that works as a
        // key (the local servers' tokens; the endpoint list itself goes with the settings, its tokens only with the keys; a sign-in, 0.1.47).
        foreach (var setting in Stores.SettingKeys.All.Where(s => !s.Part.Kept(contents)))
        {
            await setting.Rows(db).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }

        // Then every table of a part that was not chosen (S4: one list, BackupTables; the order clears the rows that point at others first).
        foreach (var table in BackupTables.All.Where(t => !t.Part.Kept(contents)))
        {
            await table.ClearAsync(db, cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
