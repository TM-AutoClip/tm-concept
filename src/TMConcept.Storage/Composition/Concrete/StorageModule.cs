using Microsoft.Extensions.DependencyInjection;
using TMConcept.Core.Paths;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;

namespace TMConcept.Storage.Composition;

/// <summary>
/// Registers the database (one for the app, with the one <see cref="IDatabaseWork"/> whose writer gates every writer shares), its schema
/// steps and their data steps (one sealed class per step that has one, <see cref="IMigrationDataStep"/>), the key file, the vault and the
/// backups. The app registers the key protectors, the database key and the key derivation cost itself.
/// </summary>
public sealed class StorageModule : IStorageModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IDatabaseWork, DatabaseWork>();
        services.AddSingleton<IKeyFile, KeyFile>();
        AddDataSteps(services);
        services.AddSingleton<ISchemaSteps, EfSchemaSteps>();
        services.AddSingleton(s => new ConceptDatabase(s.GetRequiredService<IAppPaths>(), s.GetRequiredService<DatabaseKey>(),
            s.GetRequiredService<IDatabaseWork>(), s.GetRequiredService<ISchemaSteps>()));
        // Plan 0.1.95: the models a saved key cannot reach; the store takes the stores' contract over the database (internal constructor).
        services.AddSingleton<Core.Models.IModelAccessStore>(s => new Stores.ModelAccessStore(s.GetRequiredService<ConceptDatabase>(),
            s.GetRequiredService<TimeProvider>(), s.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Stores.ModelAccessStore>>()));
        services.AddSingleton<Core.Models.IModelAccess>(s => s.GetRequiredService<Core.Models.IModelAccessStore>());
        services.AddSingleton<Vault>();
        services.AddSingleton<IVault>(s => s.GetRequiredService<Vault>());
        // 0.1.88 (big classes 3): the backup service's parts.
        services.AddSingleton<IBackupSettings, BackupSettings>();
        services.AddSingleton<IBackupPassword, BackupPassword>();
        services.AddSingleton<IBackupFolder, BackupFolder>();
        services.AddSingleton<IBackupAttachments, BackupAttachments>();
        services.AddSingleton<IBackupSeal, BackupSeal>();
        services.AddSingleton<IBackupLimits>(BackupLimits.Default);
        services.AddSingleton<IBackupVerifier, BackupVerifier>();
        services.AddSingleton<IBackupCreator, BackupCreator>();
        services.AddSingleton<IBackupRestorer, BackupRestorer>();
        services.AddSingleton<BackupService>();
        services.AddSingleton<IBackupService>(s => s.GetRequiredService<BackupService>());
    }

    /// <summary>
    /// The data steps of the schema steps, one line each (0.1.83). A new schema step whose rows need values gets its own sealed class here;
    /// two for one step name stop the app at the first database use (<see cref="EfSchemaSteps"/>). <see cref="Version0190DataStep"/> reads the
    /// picture shapes (<see cref="Core.Frames.IFrameShapeCatalog"/>), registered by the app with the other prompt catalogs.
    /// </summary>
    internal static void AddDataSteps(IServiceCollection services)
    {
        services.AddSingleton<IMigrationDataStep, Version0118DataStep>();
        services.AddSingleton<IMigrationDataStep, Version0163DataStep>();
        services.AddSingleton<IMigrationDataStep, Version0165DataStep>();
        services.AddSingleton<IMigrationDataStep, Version0192DataStep>();
        services.AddSingleton<IMigrationDataStep, Version0190DataStep>();
        services.AddSingleton<IMigrationDataStep, Version0192DirectionDataStep>();
    }
}
