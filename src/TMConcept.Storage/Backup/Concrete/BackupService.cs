using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;
using TMConcept.Storage.Crypto;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;

namespace TMConcept.Storage.Backup;

/// <summary>
/// Backups as one file (<c>.tmcbak</c>): <see cref="SealedBox"/> (Argon2id + AES-256-GCM, the backup password) with the magic word
/// <c>TMCBAK03</c> around [header length (4, LE) | header JSON (<see cref="BackupHeader"/>) | database key (32) | encrypted database copy |
/// channel photo files | document copies]. What goes in is chosen (<see cref="BackupContents"/>): API keys only when chosen (allowed because the whole file is
/// password-encrypted), profiles with their model choices, their channel photos and their documents (0.1.21: the
/// records, passages and vectors in the database copy, the app's copies of the files after the photos), concepts with the trash, the
/// video list and the costs, settings (with the templates). The copy is made with SQLite's online backup into a file encrypted with the same key, so no plain data is written to
/// disk at any moment; what was not chosen, the stored backup key and the backup bookkeeping are deleted from the copy before it is sealed.
/// Videos are never in a backup. The backup password is required at the first start; the key derived from it is kept only in the encrypted
/// database (never in a backup file), so daily backups need no password. Opening a backup always needs the password; changing it needs the
/// current one. A forgotten backup password cannot be recovered. A restore is possible only while there is no database yet (first start),
/// says what the file holds before anything is replaced, and brings back exactly that. Only this file format is restored: a file of
/// format 02 (0.1.1–0.1.5) is refused with <see cref="BackupRefusedException"/> before anything changes. The database inside records its
/// schema steps (since 0.1.17): an older one is upgraded through every step it lacks while it is restored; one made before upgrades were
/// recorded, or by a newer version, is refused.
/// </summary>
public sealed class BackupService(IAppPaths paths, DatabaseKey key, Vault vault, ConceptDatabase database, KdfParameters kdf,
    TimeProvider clock, ILogger<BackupService> logger)
{
    private const string KeySetting = "backup-key";
    private const string LastSetting = "backup-last";
    private const string ManualLastSetting = "backup-last-manual";
    private const string ContentsSetting = "backup-contents";

    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("TMCBAK03");

    /// <summary>The most bytes of document copies in one backup (<see cref="BackupRules.DocumentBytesMax"/>; tests set a small one).</summary>
    internal long DocumentBytesMax { get; set; } = BackupRules.DocumentBytesMax;

    // Every backup file starts with "TMCBAK" and its two-digit format.
    private static readonly byte[] MagicFamily = Encoding.ASCII.GetBytes("TMCBAK");

    /// <summary>Whether a backup password was set.</summary>
    public async Task<bool> HasPasswordAsync(CancellationToken cancellationToken) => await LoadKeyAsync(cancellationToken).ConfigureAwait(false) is not null;

    /// <summary>Sets the backup password (first start, restore); later backups open with it. A change goes through <see cref="ChangePasswordAsync"/>.</summary>
    public async Task SetPasswordAsync(string password, CancellationToken cancellationToken)
    {
        if (!BackupPasswordPolicy.IsAcceptable(password))
        {
            throw new ArgumentException($"The backup password must be at least {BackupPasswordPolicy.MinimumLength} characters.", nameof(password));
        }

        var derived = SealedBox.Derive(password, kdf);
        var record = new BackupKeyRecord
        {
            Salt = Convert.ToBase64String(derived.Salt),
            MemoryKiB = derived.Kdf.MemoryKiB,
            Iterations = derived.Kdf.Iterations,
            Parallelism = derived.Kdf.Parallelism,
            Key = Convert.ToBase64String(derived.Key),
        };
        CryptographicOperations.ZeroMemory(derived.Key);
        await WriteSettingAsync(KeySetting, JsonSerializer.Serialize(record, StorageJsonContext.Default.BackupKeyRecord), cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Backup password set");
    }

    /// <summary>Whether <paramref name="password"/> is the current backup password (false when none is set).</summary>
    public async Task<bool> VerifyPasswordAsync(string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(password);
        if (await LoadKeyAsync(cancellationToken).ConfigureAwait(false) is not { } stored)
        {
            return false;
        }

        var candidate = SealedBox.Derive(password, stored.Salt, stored.Kdf);
        try
        {
            return CryptographicOperations.FixedTimeEquals(candidate, stored.Key);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(candidate);
            CryptographicOperations.ZeroMemory(stored.Key);
        }
    }

    /// <summary>
    /// Changes the backup password: refused (false, logged as a warning without any password) when <paramref name="current"/> is not the
    /// current one, so a person at an unlocked computer cannot take the backups over. Later backups open with the new password, older files
    /// with the old one.
    /// </summary>
    public async Task<bool> ChangePasswordAsync(string current, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (!await VerifyPasswordAsync(current, cancellationToken).ConfigureAwait(false))
        {
            logger.LogWarning("Backup password change refused: the current password was wrong");
            return false;
        }

        await SetPasswordAsync(password, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Backup password changed");
        return true;
    }

    /// <summary>
    /// When the last automatic backup (the daily one, with what automatic backups hold) was written; <c>null</c> before the first. Only this
    /// one decides whether the daily backup is due, so a partial "Back up now" never stands in for it.
    /// </summary>
    public async Task<DateTimeOffset?> LastBackupAsync(CancellationToken cancellationToken) => await TimeSettingAsync(LastSetting, cancellationToken).ConfigureAwait(false);

    /// <summary>When the last backup of any kind (daily, Back up now, before a change) was written; <c>null</c> before the first (shown on the page).</summary>
    public async Task<DateTimeOffset?> LastAnyBackupAsync(CancellationToken cancellationToken)
    {
        var daily = await TimeSettingAsync(LastSetting, cancellationToken).ConfigureAwait(false);
        var other = await TimeSettingAsync(ManualLastSetting, cancellationToken).ConfigureAwait(false);
        return daily is null ? other : other is null ? daily : daily > other ? daily : other;
    }

    /// <summary>What automatic backups hold (<see cref="BackupContents.Automatic"/> until the user saves a choice).</summary>
    public async Task<BackupContents> AutomaticContentsAsync(CancellationToken cancellationToken)
    {
        var row = await SettingAsync(ContentsSetting, cancellationToken).ConfigureAwait(false);
        if (row is null)
        {
            return BackupContents.Automatic;
        }

        try
        {
            return JsonSerializer.Deserialize(row.Value, StorageJsonContext.Default.BackupContents) is { IsValid: true } saved ? saved : BackupContents.Automatic;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "The saved contents of automatic backups are damaged; the default (everything except the keys) is used");
            return BackupContents.Automatic;
        }
    }

    /// <summary>Saves what automatic backups hold.</summary>
    public async Task SaveAutomaticContentsAsync(BackupContents contents, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contents);
        if (!contents.IsValid)
        {
            throw new ArgumentException("Nothing is chosen, or concepts without their profiles.", nameof(contents));
        }

        await WriteSettingAsync(ContentsSetting, JsonSerializer.Serialize(contents, StorageJsonContext.Default.BackupContents), cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Setting changed: automatic backups hold {Contents}", contents);
    }

    /// <summary>Writes a backup of the open database with <paramref name="contents"/> to <paramref name="target"/>.</summary>
    public async Task CreateAsync(string target, BackupContents contents, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(target);
        ArgumentNullException.ThrowIfNull(contents);
        if (!contents.IsValid)
        {
            throw new ArgumentException("Nothing is chosen, or concepts without their profiles.", nameof(contents));
        }

        var backupKey = await LoadKeyAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("No backup password was set.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(target))!);
        var copy = TemporaryFile();
        var dek = key.Copy();
        byte[]? plain = null;
        try
        {
            var passphrase = key.Passphrase();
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
                    if (await ReadImageAsync(file, cancellationToken).ConfigureAwait(false) is { } bytes)
                    {
                        images.Add(bytes);
                        header.Images.Add(new BackupImage { Path = file, Length = bytes.Length, Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)) });
                    }
                }

                // The app's copies of the documents (the documents folder; the rows are in the copy only when the profiles are), the smallest
                // first, up to DocumentBytesMax: past it the largest are left out with their records and passages kept.
                var stored = (await db.Documents.Select(d => d.StoredFile).ToListAsync(cancellationToken).ConfigureAwait(false)).Where(f => f.Length > 0)
                    .Distinct(StringComparer.Ordinal).Select(f => (File: f, Size: DocumentSize(f))).OrderBy(d => d.Size).ToList();
                var documentBytes = 0L;
                var leftOut = new List<long>();
                foreach (var (file, size) in stored)
                {
                    if (documentBytes + size > DocumentBytesMax)
                    {
                        leftOut.Add(size);
                        continue;
                    }

                    if (await ReadDocumentAsync(file, cancellationToken).ConfigureAwait(false) is { } bytes)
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
                        leftOut.Count, leftOut.Sum() >> 20, DocumentBytesMax >> 20);
                }
            }

            SqliteConnection.ClearAllPools();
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
            var sealedData = SealedBox.Seal(Magic, backupKey, plain);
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
            Delete(copy);
        }
    }

    /// <summary>
    /// Writes a backup into the backup folder now: with <paramref name="contents"/> (Back up now: its own files and its own last
    /// <see cref="BackupRules.Keep"/>, never counted as the daily backup), or what automatic backups hold when null (the daily kind).
    /// </summary>
    public async Task<string> CreateInFolderAsync(BackupContents? contents, CancellationToken cancellationToken) => contents is null
        ? await CreateNamedAsync(BackupRules.Prefix, await AutomaticContentsAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false)
        : await CreateNamedAsync(BackupRules.ManualPrefix, contents, cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// The extra backup before a large change (a profile deleted, <see cref="BackupRules.BulkChange"/> or more concepts deleted for good):
    /// taken before the change, so the data can come back: always the profiles and the concepts (what such a change removes), the API keys
    /// and settings as automatic backups hold them. Kept apart from the daily ones (the last
    /// <see cref="BackupRules.Keep"/> of each), so a busy day does not push the older days out. <c>null</c> when no backup password is set (logged).
    /// </summary>
    public async Task<string?> CreateBeforeChangeAsync(string reason, CancellationToken cancellationToken)
    {
        if (!await HasPasswordAsync(cancellationToken).ConfigureAwait(false))
        {
            logger.LogWarning("No backup before the change ({Reason}): no backup password is set", reason);
            return null;
        }

        var automatic = await AutomaticContentsAsync(cancellationToken).ConfigureAwait(false);
        var contents = new BackupContents { Keys = automatic.Keys, Settings = automatic.Settings, Profiles = true, Concepts = true };
        var file = await CreateNamedAsync(BackupRules.ChangePrefix, contents, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Backup before a change written ({Reason})", reason);
        return file;
    }

    /// <summary>
    /// The daily backup: written when the last one is not from today (local date). Returns the file, or <c>null</c> when none was due or no
    /// password is set (the reason is logged).
    /// </summary>
    public async Task<string?> RunDailyAsync(CancellationToken cancellationToken)
    {
        if (!await HasPasswordAsync(cancellationToken).ConfigureAwait(false))
        {
            logger.LogWarning("Daily backup skipped: no backup password is set");
            return null;
        }

        var today = clock.GetLocalNow().Date;
        if (await LastBackupAsync(cancellationToken).ConfigureAwait(false) is { } last && TimeZoneInfo.ConvertTime(last, clock.LocalTimeZone).Date >= today)
        {
            return null;
        }

        return await CreateInFolderAsync(null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The backups in the backup folder, newest first.</summary>
    public IReadOnlyList<BackupFile> List()
    {
        if (!Directory.Exists(paths.BackupDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(paths.BackupDirectory, "*" + BackupRules.Extension)
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.Name, StringComparer.Ordinal)
            .Select(f => new BackupFile(f.FullName, new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero), f.Length))
            .ToList();
    }

    /// <summary>What a backup holds, without restoring anything (shown before a restore). <see cref="SealedBoxException"/> as for a restore.</summary>
    public Task<RestoreReport> InspectAsync(string source, string password, CancellationToken cancellationToken) =>
        InspectAsync(source, password, null, cancellationToken);

    /// <summary>
    /// <see cref="InspectAsync(string, string, CancellationToken)"/>; <paramref name="progress"/> hears <see cref="RestoreStage.Opening"/> and
    /// <see cref="RestoreStage.Checking"/>.
    /// </summary>
    public async Task<RestoreReport> InspectAsync(string source, string password, IProgress<RestoreStage>? progress, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(source);
        progress?.Report(RestoreStage.Opening);
        var payload = await OpenAsync(source, password, cancellationToken).ConfigureAwait(false);
        var copy = TemporaryFile();
        try
        {
            // A copy that does not open is refused here already, before the page offers to restore it.
            progress?.Report(RestoreStage.Checking);
            await File.WriteAllBytesAsync(copy, payload.Database.ToArray(), cancellationToken).ConfigureAwait(false);
            await VerifyAsync(copy, payload.Key, cancellationToken).ConfigureAwait(false);
            return Report(payload.Header);
        }
        finally
        {
            payload.Clear();
            Delete(copy);
        }
    }

    /// <summary>
    /// Restores a backup into this computer's data folder: exactly what it holds (the database copy, and the channel photo files of its
    /// profiles into the library folder). Allowed only before a database exists (first start). The key is sealed again with
    /// <paramref name="protector"/> (this computer's keyring or a master password). <see cref="SealedBoxException"/> for a wrong password or
    /// a damaged file — the two are deliberately not told apart.
    /// </summary>
    public Task<RestoreReport> RestoreAsync(string source, string password, IKeyProtector protector, CancellationToken cancellationToken) =>
        RestoreAsync(source, password, protector, null, cancellationToken);

    /// <summary>
    /// <see cref="RestoreAsync(string, string, IKeyProtector, CancellationToken)"/>; <paramref name="progress"/> hears each
    /// <see cref="RestoreStage"/>.
    /// </summary>
    public async Task<RestoreReport> RestoreAsync(string source, string password, IKeyProtector protector, IProgress<RestoreStage>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(source);
        ArgumentNullException.ThrowIfNull(protector);
        if (vault.State != VaultState.NotCreated)
        {
            throw new InvalidOperationException("A backup can be restored only at the first start, before any data exists.");
        }

        progress?.Report(RestoreStage.Opening);
        var payload = await OpenAsync(source, password, cancellationToken).ConfigureAwait(false);
        var copy = TemporaryFile();
        try
        {
            progress?.Report(RestoreStage.Checking);
            await File.WriteAllBytesAsync(copy, payload.Database.ToArray(), cancellationToken).ConfigureAwait(false);
            await VerifyAsync(copy, payload.Key, cancellationToken).ConfigureAwait(false);
            progress?.Report(RestoreStage.Installing);
            if (File.Exists(paths.DatabaseFile))
            {
                // A database file without a key file cannot be opened by anyone; it is moved aside, never deleted.
                DatabaseWork.ReleaseFiles(paths.DatabaseFile);
                File.Move(paths.DatabaseFile, paths.DatabaseFile + ".orphan-" + clock.GetUtcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
            }

            await vault.InstallAsync(copy, payload.Key, protector, cancellationToken).ConfigureAwait(false);
            progress?.Report(RestoreStage.WritingImages);
            var images = await RestoreImagesAsync(payload, cancellationToken).ConfigureAwait(false);
            var documents = await RestoreDocumentsAsync(payload, cancellationToken).ConfigureAwait(false);
            logger.LogInformation("Restore: {Documents} of {All} document copies written back", documents, payload.Header.Documents.Count);

            // The backup carries no backup key: it is derived again from the password just entered, so daily backups go on without asking.
            await SetPasswordAsync(password, cancellationToken).ConfigureAwait(false);
            var report = await ReportAsync(payload.Header, images, cancellationToken).ConfigureAwait(false);
            logger.LogInformation("Restore finished: {Keys} API keys, {Profiles} profiles, {Images} channel photos, {Concepts} concepts, {Videos} videos (holds {Contents})",
                report.Keys, report.Profiles, report.Images, report.Concepts, report.Videos, report.Contents);
            return report;
        }
        finally
        {
            payload.Clear();
            Delete(copy);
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
        string[] bookkeeping = [KeySetting, LastSetting, ManualLastSetting];
        await db.Settings.Where(s => bookkeeping.Contains(s.Key)).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        if (!contents.Keys)
        {
            await db.ApiKeys.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);

            // The tokens of local servers are keys too: the endpoint list goes with the settings, its tokens only with the keys.
            await db.Settings.Where(s => s.Key == Stores.EndpointStore.TokensSetting).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);

            // A sign-in (0.1.47, "Sign in with Google": the client secret and the refresh token) is a key too.
            await db.Settings.Where(s => EF.Functions.Like(s.Key, Stores.SignInStore.Prefix + "%")).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }

        if (!contents.Concepts || !contents.Profiles)
        {
            await db.QueueItems.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.VideoCosts.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.Videos.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.Embeddings.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.Concepts.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.TopicSuggestions.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.ConceptWishes.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.VideoRatings.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.Runs.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }

        if (!contents.Profiles)
        {
            await db.DocumentChunkVectors.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.DocumentChunks.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.DocumentPages.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.Documents.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.ProfileStepModels.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.ProfileChoices.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.Profiles.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }

        if (!contents.Settings)
        {
            await db.Settings.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.Pronunciations.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.VoiceSamples.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await db.VideoStyles.ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<byte[]?> ReadImageAsync(string stored, CancellationToken cancellationToken)
    {
        try
        {
            var file = Core.Paths.LibraryPaths.Resolve(paths.LibraryDirectory, stored);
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

    /// <summary>The size of a document's copy (0 when it is missing or cannot be read; the read then says why).</summary>
    private long DocumentSize(string stored)
    {
        try
        {
            var file = new FileInfo(Core.Paths.LibraryPaths.Resolve(DocumentsFolder, stored));
            return file.Exists ? file.Length : 0;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The size of a document's copy could not be read for the backup");
            return 0;
        }
    }

    private async Task<byte[]?> ReadDocumentAsync(string stored, CancellationToken cancellationToken)
    {
        try
        {
            var file = Core.Paths.LibraryPaths.Resolve(DocumentsFolder, stored);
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

    /// <summary>The folder of the documents' copies (the same as the documents library's).</summary>
    private string DocumentsFolder => System.IO.Path.Combine(paths.DataDirectory, "documents");

    /// <summary>Writes the document copies back (after the images); a different file already at a path is moved aside.</summary>
    private async Task<int> RestoreDocumentsAsync(BackupPayload payload, CancellationToken cancellationToken)
    {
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

                var target = Core.Paths.LibraryPaths.Resolve(DocumentsFolder, document.Path);
                if (File.Exists(target))
                {
                    File.Move(target, target + ".before-restore-" + clock.GetUtcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
                }

                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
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

    /// <summary>Writes the image files back; a different file already at a path is moved aside (never overwritten or deleted).</summary>
    private async Task<int> RestoreImagesAsync(BackupPayload payload, CancellationToken cancellationToken)
    {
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

                var target = Core.Paths.LibraryPaths.Resolve(paths.LibraryDirectory, image.Path);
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

    private static async Task<BackupPayload> OpenAsync(string source, string password, CancellationToken cancellationToken)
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

    private async Task<DerivedKey?> LoadKeyAsync(CancellationToken cancellationToken)
    {
        var row = await SettingAsync(KeySetting, cancellationToken).ConfigureAwait(false);
        if (row is null)
        {
            return null;
        }

        var record = JsonSerializer.Deserialize(row.Value, StorageJsonContext.Default.BackupKeyRecord)
            ?? throw new InvalidDataException("The stored backup key is damaged.");
        return new DerivedKey(Convert.FromBase64String(record.Salt), new KdfParameters(record.MemoryKiB, record.Iterations, record.Parallelism),
            Convert.FromBase64String(record.Key));
    }

    private async Task<string> CreateNamedAsync(string prefix, BackupContents contents, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var target = Path.Combine(paths.BackupDirectory, prefix + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + BackupRules.Extension);
        await CreateAsync(target, contents, cancellationToken).ConfigureAwait(false);
        Prune(prefix);
        await WriteSettingAsync(prefix == BackupRules.Prefix ? LastSetting : ManualLastSetting, now.UtcTicks.ToString(CultureInfo.InvariantCulture), cancellationToken)
            .ConfigureAwait(false);
        return target;
    }

    private async Task<DateTimeOffset?> TimeSettingAsync(string name, CancellationToken cancellationToken)
    {
        var row = await SettingAsync(name, cancellationToken).ConfigureAwait(false);
        return row is not null && long.TryParse(row.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
            ? new DateTimeOffset(ticks, TimeSpan.Zero)
            : null;
    }

    private async Task WriteSettingAsync(string name, string value, CancellationToken cancellationToken)
    {
        await database.WriteAsync(async db =>
        {
            await db.UpsertAsync(new SettingRow { Key = name, Value = value }, s => s.Key == name, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    private async Task<SettingRow?> SettingAsync(string name, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<SettingRow?>(async db =>
        {
            return await db.Settings.FirstOrDefaultAsync(s => s.Key == name, cancellationToken).ConfigureAwait(false);
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Keeps the newest <see cref="BackupRules.Keep"/> files of one kind (daily, Back up now, or before a change).</summary>
    private void Prune(string prefix)
    {
        // Each kind is its prefix followed by the date (a digit), so "tm-concept-" never takes the manual or change files in.
        bool Kind(string name) => name.Length > prefix.Length && name.StartsWith(prefix, StringComparison.Ordinal) && char.IsAsciiDigit(name[prefix.Length]);
        foreach (var old in List().Where(f => Kind(System.IO.Path.GetFileName(f.Path))).Skip(BackupRules.Keep))
        {
            try
            {
                File.Delete(old.Path);
            }
            catch (IOException ex)
            {
                logger.LogWarning(ex, "Old backup could not be deleted");
            }
        }
    }

    /// <summary>
    /// Opens the temporary copy before anything is installed (the key and the file must fit; secure delete must be on), brings it to this
    /// version's schema (an older backup goes through the schema steps it lacks, on this temporary copy only), then reads one row of every
    /// table through the mapping itself (<see cref="ReadEveryTableAsync"/>). A backup made before upgrades were recorded (0.1.16 and
    /// earlier) or by a newer version is refused here, before anything is installed (<see cref="BackupRefusedException"/>), not later on the
    /// first page that reads it.
    /// </summary>
    private async Task VerifyAsync(string file, byte[] dek, CancellationToken cancellationToken)
    {
        try
        {
            await using var db = await ConceptDatabase.OpenAsync(ConceptDatabase.ConnectionString(file, Convert.ToHexString(dek)), cancellationToken)
                .ConfigureAwait(false);

            // No table is read through the mapping before the schema steps: a later version may change it, and an older backup must still
            // reach its upgrade. A wrong key or a damaged file fails the first read of the upgrade itself (SqliteException below).
            try
            {
                await ConceptDatabase.EnsureSchemaAsync(db, cancellationToken, logger).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                logger.LogError(ex, "Restore refused: the backup's database cannot be used");
                throw new BackupRefusedException(ex.Message, ex);
            }

            try
            {
                await ReadEveryTableAsync(db, cancellationToken).ConfigureAwait(false);
            }
            catch (SqliteException ex)
            {
                // The file opened with the key, so it is not damaged: its tables do not fit this version's mapping (another version's layout).
                logger.LogError(ex, "Restore refused: the backup's tables do not fit this version");
                throw new BackupRefusedException("The backup's tables do not fit this version: " + ex.Message, ex);
            }
        }
        catch (SqliteException ex)
        {
            throw new SealedBoxException("The database inside the backup does not open; the backup is damaged.", ex);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
        }
    }

    /// <summary>
    /// One whole row of every mapped table (every column by its name, as the pages read them): a table or a column this version maps but
    /// the file lacks throws <see cref="SqliteException"/>.
    /// </summary>
    private static async Task ReadEveryTableAsync(ConceptDbContext db, CancellationToken cancellationToken)
    {
        await db.Profiles.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.Concepts.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.Embeddings.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.Runs.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.QueueItems.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.Videos.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.VideoCosts.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.ApiKeys.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.ProfileStepModels.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.ProfileChoices.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.Settings.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.Pronunciations.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.VoiceSamples.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.TopicSuggestions.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.ConceptWishes.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.VideoRatings.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.VideoStyles.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.Documents.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.DocumentChunks.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
        await db.DocumentChunkVectors.AsNoTracking().Take(1).ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    private static RestoreReport Report(BackupHeader header) => new(header.CreatedAtUtc, header.Contents, header.KeyCount,
        header.ProfileCount, header.Images.Count, header.ConceptCount, header.VideoCount);

    private async Task<RestoreReport> ReportAsync(BackupHeader header, int images, CancellationToken cancellationToken)
    {
        return await database.ReadAsync<RestoreReport>(async db =>
        {
            return new RestoreReport(header.CreatedAtUtc, header.Contents,
                await db.ApiKeys.CountAsync(cancellationToken).ConfigureAwait(false),
                await db.Profiles.CountAsync(cancellationToken).ConfigureAwait(false),
                images,
                await db.Concepts.CountAsync(cancellationToken).ConfigureAwait(false),
                await db.Videos.CountAsync(cancellationToken).ConfigureAwait(false));
        }, cancellationToken).ConfigureAwait(false);
    }

    private string TemporaryFile()
    {
        Directory.CreateDirectory(paths.DataDirectory);
        return System.IO.Path.Combine(paths.DataDirectory, "backup-" + Guid.NewGuid().ToString("N") + ".tmp");
    }

    private void Delete(string file)
    {
        SqliteConnection.ClearAllPools();
        try
        {
            File.Delete(file);
        }
        catch (IOException ex)
        {
            // The temporary copy is encrypted; it is only left behind when Windows still holds the file. Logged, not hidden.
            logger.LogWarning(ex, "Temporary backup file could not be deleted");
        }
    }
}
