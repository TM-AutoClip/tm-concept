using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;

namespace TMConcept.Storage.Backup;

/// <summary>
/// Reading and restoring a backup file (0.1.88, big classes 3: moved unchanged out of <see cref="BackupService"/>). Opening a backup always
/// needs the password. A restore is possible only while there is no database yet (first start), says what the file holds before anything is
/// replaced, and brings back exactly that: the database copy, and the channel photo files of its profiles into the library folder. The
/// database inside records its schema steps (since 0.1.17): an older one is upgraded through every step it lacks while it is restored; one
/// made before upgrades were recorded, or by a newer version, is refused (<see cref="IBackupVerifier"/>).
/// </summary>
public sealed class BackupRestorer(IAppPaths paths, IVault vault, ConceptDatabase database, IDatabaseWork databaseWork, IBackupPassword passwords,
    IBackupAttachments attachments, IBackupFolder folder, IBackupSeal seal, IBackupVerifier verifier, TimeProvider clock, ILogger<BackupRestorer> logger)
    : IBackupRestorer
{
    /// <inheritdoc />
    public async Task<RestoreReport> InspectAsync(string source, string password, IProgress<RestoreStage>? progress, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(source);
        progress?.Report(RestoreStage.Opening);
        var payload = await seal.OpenAsync(source, password, cancellationToken).ConfigureAwait(false);
        var copy = folder.TemporaryFile();
        try
        {
            // A copy that does not open is refused here already, before the page offers to restore it.
            progress?.Report(RestoreStage.Checking);
            await File.WriteAllBytesAsync(copy, payload.Database.ToArray(), cancellationToken).ConfigureAwait(false);
            await verifier.VerifyAsync(copy, payload.Key, cancellationToken).ConfigureAwait(false);
            return Report(payload.Header);
        }
        finally
        {
            folder.Delete(copy, Convert.ToHexString(payload.Key));
            payload.Clear();
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// The key is sealed again with <paramref name="protector"/> (this computer's keyring or a master password).
    /// <see cref="Crypto.SealedBoxException"/> for a wrong password or a damaged file — the two are deliberately not told apart.
    /// </remarks>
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
        var payload = await seal.OpenAsync(source, password, cancellationToken).ConfigureAwait(false);
        var copy = folder.TemporaryFile();
        try
        {
            progress?.Report(RestoreStage.Checking);
            await File.WriteAllBytesAsync(copy, payload.Database.ToArray(), cancellationToken).ConfigureAwait(false);
            await verifier.VerifyAsync(copy, payload.Key, cancellationToken).ConfigureAwait(false);
            progress?.Report(RestoreStage.Installing);
            if (File.Exists(paths.DatabaseFile))
            {
                // A database file without a key file cannot be opened by anyone; it is moved aside, never deleted.
                databaseWork.ReleaseFiles(paths.DatabaseFile);
                File.Move(paths.DatabaseFile, paths.DatabaseFile + ".orphan-" + clock.GetUtcNow().ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
            }

            await vault.InstallAsync(copy, payload.Key, protector, cancellationToken).ConfigureAwait(false);
            progress?.Report(RestoreStage.WritingImages);
            var images = await attachments.RestoreImagesAsync(payload, cancellationToken).ConfigureAwait(false);
            var documents = await attachments.RestoreDocumentsAsync(payload, cancellationToken).ConfigureAwait(false);
            logger.LogInformation("Restore: {Documents} of {All} document copies written back", documents, payload.Header.Documents.Count);

            // The backup carries no backup key: it is derived again from the password just entered, so daily backups go on without asking.
            await passwords.SetPasswordAsync(password, cancellationToken).ConfigureAwait(false);
            var report = await ReportAsync(payload.Header, images, cancellationToken).ConfigureAwait(false);
            logger.LogInformation("Restore finished: {Keys} API keys, {Profiles} profiles, {Images} channel photos, {Concepts} concepts, {Videos} videos (holds {Contents})",
                report.Keys, report.Profiles, report.Images, report.Concepts, report.Videos, report.Contents);
            return report;
        }
        finally
        {
            folder.Delete(copy, Convert.ToHexString(payload.Key));
            payload.Clear();
        }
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
}
