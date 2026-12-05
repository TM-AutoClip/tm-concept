using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TMConcept.Storage.Composition;
using TMConcept.Storage.Crypto;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;

namespace TMConcept.Tests.Storage;

/// <summary>A vault with a master-password protector (works on every OS) in a temp folder.</summary>
internal sealed class StorageHarness : IDisposable
{
    public StorageHarness(string password = "correct horse battery")
    {
        Passwords = new FixedPasswords(password);
        Protector = new PasswordKeyProtector(Passwords, KdfParameters.Fast);
        Database = new ConceptDatabase(Paths, Key, Work, CreatingSteps);
        Vault = new Vault(Paths, Key, [Protector], Database, Work, new KeyFile(), NullLogger<Vault>.Instance);
    }

    /// <summary>
    /// The app's schema steps with its data steps, taken from <see cref="StorageModule.AddDataSteps"/> itself (0.1.83 review: never a copy of
    /// the list, so a step registered later is in every harness-based upgrade test too).
    /// </summary>
    public static EfSchemaSteps Steps { get; } = ModuleSteps();

    /// <summary>
    /// The steps this harness's database goes through: the app's steps with the one-call shortcut for a new file only
    /// (<see cref="QuickNewFileSchemaSteps"/>, test speed 5 Dec 2026), both over the same data steps; an older file is upgraded step by step.
    /// </summary>
    private static QuickNewFileSchemaSteps CreatingSteps { get; } = new(AppDataSteps());

    /// <summary>This harness's database work (its writer gates); the vault, the database and the backups share it, as in the app.</summary>
    public DatabaseWork Work { get; } = new();

    public TempPaths Paths { get; } = new();

    public DatabaseKey Key { get; } = new();

    public FixedPasswords Passwords { get; }

    public PasswordKeyProtector Protector { get; }

    public Vault Vault { get; }

    public ConceptDatabase Database { get; }

    /// <summary>This harness's database file.</summary>
    public string ConnectionString => ConceptDatabase.ConnectionString(Paths.DatabaseFile, Key.Passphrase());

    /// <summary>Runs <paramref name="query"/> on a database file (through EF Core, as the app reads it).</summary>
    public static async Task<T> QueryAsync<T>(string connectionString, Func<ConceptDbContext, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        await using var db = await ConceptDatabase.OpenAsync(connectionString, CancellationToken.None);
        return await query(db);
    }

    /// <summary>Runs <paramref name="query"/> on this harness's database.</summary>
    public Task<T> QueryAsync<T>(Func<ConceptDbContext, Task<T>> query) => QueryAsync(ConnectionString, query);

    public static async Task<StorageHarness> CreatedAsync()
    {
        var harness = new StorageHarness();
        await harness.Vault.CreateAsync(harness.Protector, CancellationToken.None);
        return harness;
    }

    public void Dispose() => Paths.Dispose();

    private static EfSchemaSteps ModuleSteps() => new(AppDataSteps());

    /// <summary>
    /// New instances of the app's data steps, from <see cref="StorageModule.AddDataSteps"/> itself, with the picture shapes the app registers
    /// and the job shape beside them (Version0190 reads the shapes, Version0192Direction the job shape).
    /// </summary>
    public static List<IMigrationDataStep> AppDataSteps()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Styled.Frames);
        services.AddSingleton(Styled.JobShape);
        StorageModule.AddDataSteps(services);
        using var provider = services.BuildServiceProvider();
        return provider.GetServices<IMigrationDataStep>().ToList();
    }
}
