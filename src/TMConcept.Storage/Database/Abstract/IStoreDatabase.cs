namespace TMConcept.Storage.Database;

/// <summary>
/// What a store needs of the database (plan 0.1.95; the design step the concrete dependency baseline names for "ConceptDatabase"): reads
/// and writes over the internal context, through the database's one writer gate. Internal like the context it hands out, so a store takes
/// this contract through an internal constructor that the storage module registers, never the concrete database.
/// </summary>
internal interface IStoreDatabase
{
    /// <summary>Reads: <paramref name="work"/> on its own connection, on the thread pool (reads run side by side).</summary>
    Task<T> ReadAsync<T>(Func<ConceptDbContext, Task<T>> work, CancellationToken cancellationToken);

    /// <summary>Writes: <paramref name="work"/> on its own connection after every earlier write to the file has ended (one writer at a time).</summary>
    Task<T> WriteAsync<T>(Func<ConceptDbContext, Task<T>> work, CancellationToken cancellationToken);

    /// <summary>
    /// Told after a store wrote what pages read once and keep (their model bars); the store calls it after its write ended without an error.
    /// </summary>
    Core.Settings.ISettingsWriteNotice Writes { get; }
}
