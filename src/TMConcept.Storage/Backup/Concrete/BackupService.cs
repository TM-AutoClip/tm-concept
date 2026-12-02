using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;
using TMConcept.Storage.Crypto;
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
/// <remarks>
/// 0.1.88 (big classes 3): this class keeps the kinds of backups and when they are due, and hands the work to its parts, each bound to an
/// interface and made by the container: writing a file (<see cref="IBackupCreator"/>), reading and restoring one (<see cref="IBackupRestorer"/>
/// with the check of its copy, <see cref="IBackupVerifier"/>, and the sealed format, <see cref="IBackupSeal"/>), the password
/// (<see cref="IBackupPassword"/>), the settings rows (<see cref="IBackupSettings"/>), the folder (<see cref="IBackupFolder"/>) and the photos
/// and documents a backup carries (<see cref="IBackupAttachments"/>). Until then it held all of them (803 lines).
/// </remarks>
public sealed class BackupService(IAppPaths paths, IBackupPassword passwords, IBackupSettings settings, IBackupCreator creator, IBackupRestorer restorer,
    IBackupFolder folder, TimeProvider clock, ILogger<BackupService> logger) : IBackupService
{
    /// <summary>The most bytes of document copies in one backup (<see cref="BackupRules.DocumentBytesMax"/>; tests set a small one).</summary>
    internal long DocumentBytesMax
    {
        get => creator.DocumentBytesMax;
        set => creator.DocumentBytesMax = value;
    }

    /// <inheritdoc />
    public Task<bool> HasPasswordAsync(CancellationToken cancellationToken) => passwords.HasPasswordAsync(cancellationToken);

    /// <inheritdoc />
    public Task SetPasswordAsync(string password, CancellationToken cancellationToken) => passwords.SetPasswordAsync(password, cancellationToken);

    /// <inheritdoc />
    public Task<bool> VerifyPasswordAsync(string password, CancellationToken cancellationToken) => passwords.VerifyPasswordAsync(password, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ChangePasswordAsync(string current, string password, CancellationToken cancellationToken) =>
        passwords.ChangePasswordAsync(current, password, cancellationToken);

    /// <inheritdoc />
    public Task<DateTimeOffset?> LastBackupAsync(CancellationToken cancellationToken) => settings.LastBackupAsync(cancellationToken);

    /// <inheritdoc />
    public Task<DateTimeOffset?> LastAnyBackupAsync(CancellationToken cancellationToken) => settings.LastAnyBackupAsync(cancellationToken);

    /// <inheritdoc />
    public Task<BackupContents> AutomaticContentsAsync(CancellationToken cancellationToken) => settings.AutomaticContentsAsync(cancellationToken);

    /// <inheritdoc />
    public Task SaveAutomaticContentsAsync(BackupContents contents, CancellationToken cancellationToken) =>
        settings.SaveAutomaticContentsAsync(contents, cancellationToken);

    /// <inheritdoc />
    public Task CreateAsync(string target, BackupContents contents, CancellationToken cancellationToken) =>
        creator.CreateAsync(target, contents, cancellationToken);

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

    /// <inheritdoc />
    public IReadOnlyList<BackupFile> List() => folder.List();

    /// <summary>What a backup holds, without restoring anything (shown before a restore). <see cref="SealedBoxException"/> as for a restore.</summary>
    public Task<RestoreReport> InspectAsync(string source, string password, CancellationToken cancellationToken) =>
        restorer.InspectAsync(source, password, null, cancellationToken);

    /// <summary>
    /// <see cref="InspectAsync(string, string, CancellationToken)"/>; <paramref name="progress"/> hears <see cref="RestoreStage.Opening"/> and
    /// <see cref="RestoreStage.Checking"/>.
    /// </summary>
    public Task<RestoreReport> InspectAsync(string source, string password, IProgress<RestoreStage>? progress, CancellationToken cancellationToken) =>
        restorer.InspectAsync(source, password, progress, cancellationToken);

    /// <summary>
    /// Restores a backup into this computer's data folder: exactly what it holds (the database copy, and the channel photo files of its
    /// profiles into the library folder). Allowed only before a database exists (first start). The key is sealed again with
    /// <paramref name="protector"/> (this computer's keyring or a master password). <see cref="SealedBoxException"/> for a wrong password or
    /// a damaged file — the two are deliberately not told apart.
    /// </summary>
    public Task<RestoreReport> RestoreAsync(string source, string password, IKeyProtector protector, CancellationToken cancellationToken) =>
        restorer.RestoreAsync(source, password, protector, null, cancellationToken);

    /// <summary>
    /// <see cref="RestoreAsync(string, string, IKeyProtector, CancellationToken)"/>; <paramref name="progress"/> hears each
    /// <see cref="RestoreStage"/>.
    /// </summary>
    public Task<RestoreReport> RestoreAsync(string source, string password, IKeyProtector protector, IProgress<RestoreStage>? progress,
        CancellationToken cancellationToken) =>
        restorer.RestoreAsync(source, password, protector, progress, cancellationToken);

    private async Task<string> CreateNamedAsync(string prefix, BackupContents contents, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var target = Path.Combine(paths.BackupDirectory, prefix + now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + BackupRules.Extension);
        await creator.CreateAsync(target, contents, cancellationToken).ConfigureAwait(false);
        folder.Prune(prefix);
        await settings.MarkWrittenAsync(prefix, now, cancellationToken).ConfigureAwait(false);
        return target;
    }
}
