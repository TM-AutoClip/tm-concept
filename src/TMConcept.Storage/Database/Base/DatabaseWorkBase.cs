namespace TMConcept.Storage.Database;

/// <summary>The part of <see cref="IDatabaseWork"/> that is not about one database engine: work goes to the thread pool.</summary>
public abstract class DatabaseWorkBase : IDatabaseWork
{
    /// <inheritdoc />
    public Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken) => Task.Run(work, cancellationToken);

    /// <inheritdoc />
    public Task RunAsync(Func<Task> work, CancellationToken cancellationToken) => Task.Run(work, cancellationToken);

    /// <inheritdoc />
    public abstract SemaphoreSlim Writer(string file);

    /// <inheritdoc />
    public abstract void ReleaseCopy(string connectionString);

    /// <inheritdoc />
    public abstract bool ReleaseFiles(string? file = null);
}
