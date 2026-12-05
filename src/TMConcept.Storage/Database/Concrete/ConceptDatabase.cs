using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Paths;
using TMConcept.Core.Settings;
using TMConcept.Storage.Keys;

namespace TMConcept.Storage.Database;

/// <summary>
/// The encrypted database (SQLite3 Multiple Ciphers; the whole file is encrypted, table names included) through EF Core
/// (<see cref="ConceptDbContext"/>), opened for each piece of work and closed after it; the stores run each piece of work through
/// <see cref="ReadAsync{T}"/> / <see cref="WriteAsync{T}"/> (on the thread pool, writes one at a time, <see cref="IDatabaseWork"/>). The key goes in the connection string's Password
/// (Microsoft.Data.Sqlite sends it as <c>PRAGMA key</c>; SQLite3 Multiple Ciphers encrypts with its default ChaCha20-Poly1305). Pooling is
/// on (0.1.39): a closed connection stays open in the pool, so the next piece of work does not derive the key again; before a file is
/// replaced, moved, locked or upgraded the pool lets it go (<see cref="IDatabaseWork.ReleaseFiles"/>). The pool is keyed by the whole
/// connection string, key included: another key never gets a pooled connection of this one. Foreign keys are on (cascades: deleting a profile removes its concepts,
/// queue, embeddings and video records; deleting a concept removes its embedding and queue entry and leaves its videos with
/// an empty link). Secure delete (deleted content overwritten with zeros) is how SQLite3 Multiple Ciphers is built; it is checked whenever
/// a file comes in. EF Core writes every statement (no SQL is written by hand). Every connection waits for another connection's lock
/// (<see cref="WaitForLocks"/>) instead of failing at once with "database is locked". One for the app (<see cref="StorageModule"/>): the vault
/// and the backups use the same one, so they share its writer gates and schema steps.
/// </summary>
public sealed class ConceptDatabase : IConceptDatabase, IStoreDatabase
{
    private readonly IAppPaths _paths;
    private readonly IDatabaseKey _key;
    private readonly IDatabaseWork _work;
    private readonly ISchemaSteps _steps;

    /// <summary>The database of <paramref name="paths"/>' data folder, opened with <paramref name="key"/>.</summary>
    internal ConceptDatabase(IAppPaths paths, IDatabaseKey key, IDatabaseWork work, ISchemaSteps steps)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(work);
        ArgumentNullException.ThrowIfNull(steps);
        _paths = paths;
        _key = key;
        _work = work;
        _steps = steps;
    }

    /// <summary>
    /// Told after a store wrote settings that pages read once and keep (0.1.80, B6a: keys, models, profiles, the app settings); one per
    /// database, given to the pages through the container.
    /// </summary>
    public ISettingsWriteNotice Writes { get; } = new SettingsWriteNotice();

    /// <summary>Told after the concept store wrote (0.1.82): the concept board keeps its memory right for writes it did not make itself.</summary>
    public Core.Concepts.IConceptWriteNotice ConceptWrites { get; } = new Core.Concepts.ConceptWriteNotice();

    /// <summary>Opens the database of this data folder.</summary>
    internal Task<ConceptDbContext> OpenAsync(CancellationToken cancellationToken) =>
        OpenAsync(ConnectionString(_paths.DatabaseFile, _key.Passphrase()), cancellationToken);

    /// <summary>Reads: <paramref name="work"/> on its own connection, on the thread pool (reads run side by side).</summary>
    internal Task<T> ReadAsync<T>(Func<ConceptDbContext, Task<T>> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        return _work.RunAsync(async () =>
        {
            await using var db = await OpenAsync(cancellationToken).ConfigureAwait(false);
            return await work(db).ConfigureAwait(false);
        }, cancellationToken);
    }

    /// <summary><see cref="ReadAsync{T}"/> without a result.</summary>
    internal Task ReadAsync(Func<ConceptDbContext, Task> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        return ReadAsync<bool>(async db =>
        {
            await work(db).ConfigureAwait(false);
            return true;
        }, cancellationToken);
    }

    /// <summary>
    /// Writes: <paramref name="work"/> on its own connection, on the thread pool, after every earlier write to this file has ended (one
    /// writer at a time; reads are not held up). <paramref name="work"/> must not start another write itself (it would wait for its own turn).
    /// </summary>
    internal Task<T> WriteAsync<T>(Func<ConceptDbContext, Task<T>> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        return _work.RunAsync(async () =>
        {
            var writer = _work.Writer(_paths.DatabaseFile);

            // How long this write waited for an earlier one (0.1.80 Ö2): counted on the step timer, written on the lines of the steps
            // that count connections (an approval's "concepts.approve.write" shows whether it waited). A free gate is taken at once and
            // counts nothing (review: timing the free gate too counted a few ticks for every write, so nearly every line said it waited).
            if (!writer.Wait(0, cancellationToken))
            {
                var waiting = TimeProvider.System.GetTimestamp();
                await writer.WaitAsync(cancellationToken).ConfigureAwait(false);
                StepTimer.Process.CountWriterWait(TimeProvider.System.GetElapsedTime(waiting));
            }

            try
            {
                await using var db = await OpenAsync(cancellationToken).ConfigureAwait(false);
                return await work(db).ConfigureAwait(false);
            }
            finally
            {
                writer.Release();
            }
        }, cancellationToken);
    }

    /// <inheritdoc />
    Task<T> IStoreDatabase.ReadAsync<T>(Func<ConceptDbContext, Task<T>> work, CancellationToken cancellationToken) => ReadAsync(work, cancellationToken);

    /// <inheritdoc />
    Task<T> IStoreDatabase.WriteAsync<T>(Func<ConceptDbContext, Task<T>> work, CancellationToken cancellationToken) => WriteAsync(work, cancellationToken);

    /// <summary><see cref="WriteAsync{T}"/> without a result.</summary>
    internal Task WriteAsync(Func<ConceptDbContext, Task> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        return WriteAsync<bool>(async db =>
        {
            await work(db).ConfigureAwait(false);
            return true;
        }, cancellationToken);
    }

    /// <summary>Connection string of an encrypted file.</summary>
    public static string ConnectionString(string file, string passphrase) => new SqliteConnectionStringBuilder
    {
        DataSource = file,
        Password = passphrase,
        Pooling = true,
        ForeignKeys = true,
        Mode = SqliteOpenMode.ReadWriteCreate,
    }.ToString();

    /// <summary>
    /// A context on <paramref name="connectionString"/> with its connection open (one connection for the whole piece of work: opening an
    /// encrypted file derives its key, so EF Core must not open and close it around every query). Queries do not track.
    /// </summary>
    internal static async Task<ConceptDbContext> OpenAsync(string connectionString, CancellationToken cancellationToken)
    {
        var db = new ConceptDbContext(new DbContextOptionsBuilder<ConceptDbContext>()
            .UseSqlite(connectionString)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options);
        try
        {
            // Counted on the app's step timer (no line per connection; a page change writes how many it opened and how long that took).
            var start = TimeProvider.System.GetTimestamp();
            await db.Database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            WaitForLocks((SqliteConnection)db.Database.GetDbConnection());
            StepTimer.Process.CountConnection(TimeProvider.System.GetElapsedTime(start));
            return db;
        }
        catch
        {
            await db.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>
    /// Makes the open <paramref name="connection"/> wait up to <see cref="ConceptSchema.BusyWaitMilliseconds"/> for a lock another
    /// connection holds (SQLite's busy timeout, set through its API). Without it a write fails at once with "database is locked" while
    /// another piece of work reads or writes (0.1.28: a run's final update failed while the picked topics were being marked, so the run
    /// stayed "running" and a saved concept run was reported as failed): Microsoft.Data.Sqlite retries a busy statement but not the commit
    /// of an <c>UPDATE … RETURNING</c> (EF Core's update), which happens when the statement is reset.
    /// </summary>
    internal static void WaitForLocks(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        var result = SQLitePCL.raw.sqlite3_busy_timeout(connection.Handle, ConceptSchema.BusyWaitMilliseconds);
        SqliteException.ThrowExceptionForRC(result, connection.Handle);
    }

    /// <summary>
    /// Brings this data folder's database file to this version's schema (<see cref="SchemaUpgrader"/>): a new file gets its tables, an older
    /// one goes through every schema step it lacks after a copy of it is kept under the backup folder, a file that cannot be upgraded throws
    /// <see cref="DatabaseVersionException"/> and stays as it was. Called before the file is used (unlock, first start).
    /// </summary>
    public Task<SchemaUpgradeResult> UpgradeAsync(ILogger logger, CancellationToken cancellationToken) =>
        new SchemaUpgrader(_steps, logger, TimeProvider.System).UpgradeFileAsync(_paths.DatabaseFile, _key.Passphrase(),
            Path.Combine(_paths.BackupDirectory, ConceptSchema.UpgradeBackupFolder), cancellationToken);

    /// <summary>
    /// Brings the open <paramref name="db"/> to this version's schema in place: a new file gets its tables; a file that is itself a temporary
    /// copy (a backup being restored, an older one too) goes through the schema steps it lacks. The same refusals as
    /// <see cref="UpgradeAsync"/>; an SQLite build without secure delete is refused.
    /// </summary>
    internal Task<SchemaUpgradeResult> EnsureSchemaAsync(ConceptDbContext db, CancellationToken cancellationToken, ILogger logger) =>
        new SchemaUpgrader(_steps, logger, TimeProvider.System).UpgradeInPlaceAsync(db, cancellationToken);
}
