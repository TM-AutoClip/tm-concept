using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TMConcept.Storage.Crypto;

namespace TMConcept.Storage.Backup;

/// <summary>
/// The sealed file format of a backup (0.1.88, big classes 3: moved unchanged out of <see cref="BackupService"/>): <see cref="SealedBox"/>
/// (Argon2id + AES-256-GCM, the backup password) with the magic word <c>TMCBAK03</c> around [header length (4, LE) | header JSON
/// (<see cref="BackupHeader"/>) | database key (32) | encrypted database copy | channel photo files | document copies]. Only this file
/// format is restored: a file of format 02 (0.1.1–0.1.5) is refused before anything changes.
/// </summary>
public sealed class BackupSeal : IBackupSeal
{
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("TMCBAK03");

    // Every backup file starts with "TMCBAK" and its two-digit format.
    private static readonly byte[] MagicFamily = Encoding.ASCII.GetBytes("TMCBAK");

    /// <inheritdoc />
    byte[] IBackupSeal.Seal(DerivedKey backupKey, byte[] plain) => SealedBox.Seal(Magic, backupKey, plain);

    /// <inheritdoc />
    async Task<BackupPayload> IBackupSeal.OpenAsync(string source, string password, CancellationToken cancellationToken)
    {
        var sealedData = await File.ReadAllBytesAsync(source, cancellationToken).ConfigureAwait(false);
        if (sealedData.Length >= Magic.Length && sealedData.AsSpan(0, MagicFamily.Length).SequenceEqual(MagicFamily)
            && !sealedData.AsSpan(0, Magic.Length).SequenceEqual(Magic))
        {
            // Another format of this app (02 = 0.1.1–0.1.5): told apart from a damaged file, and not read.
            throw new BackupRefusedException(
                $"This backup has format {Encoding.ASCII.GetString(sealedData, MagicFamily.Length, Magic.Length - MagicFamily.Length)} of another TM Concept version; only backups of this version can be restored. Nothing was restored.");
        }

        var plain = SealedBox.Open(Magic, password, sealedData);
        try
        {
            var length = plain.Length >= 4 ? BinaryPrimitives.ReadInt32LittleEndian(plain) : -1;
            if (length <= 0 || 4L + length + 32 > plain.Length)
            {
                throw new SealedBoxException("The backup content is damaged.");
            }

            var header = JsonSerializer.Deserialize(plain.AsSpan(4, length), StorageJsonContext.Default.BackupHeader)
                ?? throw new SealedBoxException("The backup content is damaged.");
            var keyAt = 4 + length;
            var databaseAt = keyAt + 32;
            var imagesAt = databaseAt + header.DatabaseLength;
            header.Documents ??= [];
            if (header.DatabaseLength <= 0 || imagesAt + header.Images.Sum(i => i.Length) + header.Documents.Sum(d => d.Length) != plain.Length
                || header.Images.Any(i => i.Length < 0) || header.Documents.Any(d => d.Length < 0))
            {
                throw new SealedBoxException("The backup content is damaged.");
            }

            return new BackupPayload(header, plain, keyAt, databaseAt, checked((int)imagesAt));
        }
        catch (JsonException ex)
        {
            CryptographicOperations.ZeroMemory(plain);
            throw new SealedBoxException("The backup content is damaged.", ex);
        }
        catch (SealedBoxException)
        {
            CryptographicOperations.ZeroMemory(plain);
            throw;
        }
    }
}
