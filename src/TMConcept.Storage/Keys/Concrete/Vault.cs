using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Paths;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Keys;

/// <summary>
/// Creates, opens and re-protects the encrypted database. A new 32-byte random key (DEK) opens the database; the DEK is stored only sealed
/// by a protector (DPAPI on Windows, Secret Service on Linux, or a master password). The user does not type anything when an operating
/// system protector is used.
/// </summary>
public sealed class Vault(IAppPaths paths, IDatabaseKey key, IEnumerable<IKeyProtector> protectors, ConceptDatabase conceptDatabase,
    IDatabaseWork databaseWork, IKeyFile keyFile, ILogger<Vault> logger) : IVault
{
    private readonly List<IKeyProtector> _protectors = protectors.ToList();

    /// <summary>Current state.</summary>
    public VaultState State => key.IsLoaded ? VaultState.Open : File.Exists(paths.KeyFile) ? VaultState.Locked : VaultState.NotCreated;

    /// <summary>The automatic protector of this computer (DPAPI / Secret Service), or <c>null</c> when none works.</summary>
    public IKeyProtector? AutomaticProtector => _protectors.FirstOrDefault(p => p.Automatic && p.IsAvailable);

    /// <summary>The master password protector.</summary>
    public IKeyProtector PasswordProtector => _protectors.First(p => p.Method == KeyMethods.Password);

    /// <summary>Method used by the current key file (<c>null</c> before creation).</summary>
    public string? Method => keyFile.Read(paths.KeyFile)?.Method;

    /// <summary>
    /// First start: a new key, sealed with <paramref name="protector"/>, and an empty database with the schema. Runs on the thread pool
    /// (sealing and opening the encrypted file derive keys; the window's thread only awaits it).
    /// </summary>
    public Task CreateAsync(IKeyProtector protector, CancellationToken cancellationToken) =>
        databaseWork.RunAsync(() => CreateWorkAsync(protector, cancellationToken), cancellationToken);

    private async Task CreateWorkAsync(IKeyProtector protector, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(protector);
        if (State != VaultState.NotCreated)
        {
            throw new InvalidOperationException("The database already exists.");
        }

        var dek = RandomNumberGenerator.GetBytes(32);
        try
        {
            var envelope = await protector.ProtectAsync(dek, cancellationToken).ConfigureAwait(false);
            key.Load(dek);
            if (File.Exists(paths.DatabaseFile))
            {
                // A database without a key file cannot be opened by anyone; it is moved aside, never deleted.
                databaseWork.ReleaseFiles(paths.DatabaseFile);
                File.Move(paths.DatabaseFile, paths.DatabaseFile + ".orphan-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture));
            }

            await using (var db = await conceptDatabase.OpenAsync(cancellationToken).ConfigureAwait(false))
            {
                await conceptDatabase.EnsureSchemaAsync(db, cancellationToken, logger).ConfigureAwait(false);
            }

            keyFile.Write(paths.KeyFile, envelope);
            logger.LogInformation("Encrypted database created (key protection: {Method})", protector.Method);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dek);
        }
    }

    /// <summary>Opens the database with the key file's protector; an exception with the reason when it cannot.</summary>
    public Task OpenAsync(CancellationToken cancellationToken) => OpenAsync(null, cancellationToken);

    /// <summary>
    /// Opens the database with the key file's protector; <paramref name="keyOpened"/> is called once the key is out of its protection, before
    /// the database is checked and upgraded (the splash names the next stage). An exception with the reason when it cannot. Runs on the
    /// thread pool: unsealing a master password (Argon2id) and opening the encrypted file derive keys, which held the unlock window's thread.
    /// </summary>
    public Task OpenAsync(Action? keyOpened, CancellationToken cancellationToken) =>
        databaseWork.RunAsync(() => OpenWorkAsync(keyOpened, cancellationToken), cancellationToken);

    private async Task OpenWorkAsync(Action? keyOpened, CancellationToken cancellationToken)
    {
        var envelope = keyFile.Read(paths.KeyFile) ?? throw new InvalidOperationException("There is no key file; the database was never created here.");
        var protector = _protectors.FirstOrDefault(p => p.Method == envelope.Method)
            ?? throw new InvalidOperationException($"The key file uses '{envelope.Method}', which this app does not know.");
        if (!protector.IsAvailable)
        {
            throw new InvalidOperationException($"The key protection '{envelope.Method}' is not available on this computer now.");
        }

        byte[] dek;
        using (StepTimer.Process.Step("startup.vault_unprotect"))
        {
            dek = await protector.UnprotectAsync(envelope, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            key.Load(dek);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dek);
        }

        keyOpened?.Invoke();
        try
        {
            // Reading the schema state (tables, recorded steps, pragmas) is the check that the key opens the file; an older file is upgraded
            // here, after a copy of it is kept (a failed upgrade leaves it as it was).
            SchemaUpgradeResult upgrade;
            using (StepTimer.Process.Step("startup.database_upgrade", countConnections: true))
            {
                upgrade = await conceptDatabase.UpgradeAsync(logger, cancellationToken).ConfigureAwait(false);
            }

            if (upgrade.Applied.Count > 0)
            {
                logger.LogInformation("The database went through {Count} schema step(s): {Steps}", upgrade.Applied.Count,
                    string.Join(", ", upgrade.Applied.Select(SchemaUpgrader.Name)));
            }
        }
        catch
        {
            key.Clear();
            databaseWork.ReleaseFiles();
            throw;
        }

        logger.LogInformation("Encrypted database opened (key protection: {Method})", envelope.Method);
    }

    /// <summary>
    /// Seals the open key with another protector (for example "lock with a master password") and forgets the old seal. Runs on the thread
    /// pool (a master password seal derives a key).
    /// </summary>
    public Task ChangeProtectionAsync(IKeyProtector protector, CancellationToken cancellationToken) =>
        databaseWork.RunAsync(() => ChangeProtectionWorkAsync(protector, cancellationToken), cancellationToken);

    private async Task ChangeProtectionWorkAsync(IKeyProtector protector, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(protector);

        // The database key itself does not change (only its seal), but no pooled connection outlives the old seal.
        databaseWork.ReleaseFiles();
        var old = keyFile.Read(paths.KeyFile);
        var dek = key.Copy();
        try
        {
            keyFile.Write(paths.KeyFile, await protector.ProtectAsync(dek, cancellationToken).ConfigureAwait(false));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dek);
        }

        if (old is not null && _protectors.FirstOrDefault(p => p.Method == old.Method) is { } previous)
        {
            try
            {
                await previous.ForgetAsync(old, cancellationToken).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                // The new seal is written and works; only the old copy stays behind (for example in the keyring).
                logger.LogWarning(ex, "The old key seal ({Method}) could not be removed; the key may still be in the keyring", old.Method);
            }
        }

        logger.LogInformation("Key protection changed to {Method}", protector.Method);
    }

    /// <summary>
    /// Installs a database file with its key (used by restore): the file is copied in and checked against the current schema, and only then
    /// is the key file written (sealed with this computer's protector). When the schema step fails, the copied file is removed again and no key
    /// file is written, so the folder stays "not created" and another restore can be tried.
    /// </summary>
    public async Task InstallAsync(string databaseFile, byte[] dek, IKeyProtector protector, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(protector);
        if (State == VaultState.Open)
        {
            throw new InvalidOperationException("Close the database before replacing it.");
        }

        if (File.Exists(paths.KeyFile))
        {
            throw new InvalidOperationException("A key file already exists; a backup is installed only into an empty data folder.");
        }

        var envelope = await protector.ProtectAsync(dek, cancellationToken).ConfigureAwait(false);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(paths.DatabaseFile))!);
        if (!databaseWork.ReleaseFiles(paths.DatabaseFile))
        {
            throw new InvalidOperationException("The database file is still in use; nothing was installed.");
        }

        File.Copy(databaseFile, paths.DatabaseFile, overwrite: true);
        key.Load(dek);

        // The copy is brought to this version's schema before anything uses it (an older backup goes through the schema steps it lacks; one
        // made before upgrades were recorded, or by a newer version, is refused). The key file comes after it.
        try
        {
            await using (var db = await conceptDatabase.OpenAsync(cancellationToken).ConfigureAwait(false))
            {
                await conceptDatabase.EnsureSchemaAsync(db, cancellationToken, logger).ConfigureAwait(false);
            }

            keyFile.Write(paths.KeyFile, envelope);
        }
        catch (Exception ex)
        {
            key.Clear();
            logger.LogError(ex, "The restored database does not have this version's schema; it is removed again and nothing is installed");
            databaseWork.ReleaseFiles(paths.DatabaseFile);
            try
            {
                // The removed file is this restore's own copy of the backup (the backup file itself stays where it was).
                File.Delete(paths.DatabaseFile);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                logger.LogError(cleanup, "The copy of a failed restore could not be removed; it is a database without a key file and is moved aside at the next start");
            }

            try
            {
                await protector.ForgetAsync(envelope, CancellationToken.None).ConfigureAwait(false);
            }
            catch (InvalidOperationException forget)
            {
                logger.LogWarning(forget, "The key seal of a failed restore could not be removed ({Method})", protector.Method);
            }

            throw;
        }

        logger.LogInformation("Database installed from a backup (key protection: {Method})", protector.Method);
    }

    /// <summary>Forgets the key in memory and closes the pooled connections (the database is locked again; none stays open with the key).</summary>
    public void Lock()
    {
        key.Clear();
        databaseWork.ReleaseFiles();
    }

    /// <summary>
    /// Sets a database this version cannot open aside, with its key file (renamed <c>concept.db.set-aside-…</c>, <c>key.json.set-aside-…</c>,
    /// never deleted: renamed back, the version that made it opens it again), so the next step is a first start (new, or a restore).
    /// Returns the database file's new name.
    /// </summary>
    public string SetAside()
    {
        key.Clear();
        if (!databaseWork.ReleaseFiles(paths.DatabaseFile))
        {
            logger.LogWarning("The database file is still held open while it is set aside");
        }

        var suffix = ".set-aside-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var database = paths.DatabaseFile + suffix;
        if (File.Exists(paths.DatabaseFile))
        {
            File.Move(paths.DatabaseFile, database);
        }

        if (File.Exists(paths.KeyFile))
        {
            File.Move(paths.KeyFile, paths.KeyFile + suffix);
        }

        logger.LogWarning("The database and its key file were set aside ({Suffix}); the next step is a first start", suffix);
        return database;
    }
}
