using Microsoft.Extensions.Logging.Abstractions;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Crypto;

namespace TMConcept.Tests.Storage;

/// <summary>
/// The backup service over a storage harness with the same parts and order as the app's container (0.1.88, big classes 3: the service hands
/// its work to the settings, password, folder, attachments, seal, verifier, creator and restorer; the tests keep one way to make it).
/// </summary>
internal static class BackupServices
{
    /// <summary>
    /// The service of <paramref name="h"/> with the fast key derivation; <paramref name="clock"/> = the system's when null,
    /// <paramref name="limits"/> = the app's (<see cref="BackupLimits.Default"/>) when null.
    /// </summary>
    public static BackupService Of(StorageHarness h, TimeProvider? clock = null, IBackupLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(h);
        var time = clock ?? TimeProvider.System;
        var settings = new BackupSettings(h.Database, NullLogger<BackupSettings>.Instance);
        var password = new BackupPassword(settings, KdfParameters.Fast, NullLogger<BackupPassword>.Instance);
        var folder = new BackupFolder(h.Paths, h.Work, NullLogger<BackupFolder>.Instance);
        var attachments = new BackupAttachments(h.Paths, time, NullLogger<BackupAttachments>.Instance);
        var seal = new BackupSeal();
        var verifier = new BackupVerifier(h.Database, h.Work, NullLogger<BackupVerifier>.Instance);
        var creator = new BackupCreator(h.Paths, h.Key, h.Work, password, attachments, folder, seal, limits ?? BackupLimits.Default, time,
            NullLogger<BackupCreator>.Instance);
        var restorer = new BackupRestorer(h.Paths, h.Vault, h.Database, h.Work, password, attachments, folder, seal, verifier, time,
            NullLogger<BackupRestorer>.Instance);
        return new BackupService(h.Paths, password, settings, creator, restorer, folder, time, NullLogger<BackupService>.Instance);
    }
}
