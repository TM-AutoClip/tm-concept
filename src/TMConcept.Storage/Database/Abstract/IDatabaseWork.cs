namespace TMConcept.Storage.Database;

/// <summary>
/// How a piece of database work runs (0.1.39; a service since 0.1.83, before a static class with the writer gates in a static field).
/// Microsoft.Data.Sqlite's async methods do their work on the calling thread (SQLite has no asynchronous I/O), so a store called from the
/// window's thread would read and write there: every piece of work goes to the thread pool (<see cref="RunAsync{T}"/>) and the window's thread
/// only awaits it. Writes to one file go one at a time (<see cref="Writer"/>; reads run side by side): two writers that both read first and
/// then write would otherwise end in "database is locked" (SQLite gives up at once on that deadlock, the busy wait does not help). Files are
/// let go with <see cref="ReleaseFiles"/> before one is replaced, moved or locked. One instance for the whole app (the container's), so every
/// part that writes a file shares its gate.
/// </summary>
public interface IDatabaseWork
{
    /// <summary>Runs <paramref name="work"/> on the thread pool, never on the caller's thread (or its synchronization context).</summary>
    Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken);

    /// <summary><see cref="RunAsync{T}"/> without a result.</summary>
    Task RunAsync(Func<Task> work, CancellationToken cancellationToken);

    /// <summary>The one-writer gate of <paramref name="file"/> (one per file for this instance, the app's only one).</summary>
    SemaphoreSlim Writer(string file);

    /// <summary>
    /// Closes the pooled connections of one connection string only (0.1.80, B9): a backup's temporary copy is let go without emptying the
    /// main database's pool (emptying it made every next connection derive the key again: a page's 9 connections took 76 ms instead of 3).
    /// </summary>
    void ReleaseCopy(string connectionString);

    /// <summary>
    /// Closes every pooled connection (each holds its file open) and checks that <paramref name="file"/> is no longer held by this process:
    /// <c>true</c> when it can be opened alone (or does not exist). A connection that is in use at that moment is closed when its work ends.
    /// </summary>
    bool ReleaseFiles(string? file = null);
}
