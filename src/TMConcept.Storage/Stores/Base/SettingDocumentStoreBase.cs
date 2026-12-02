using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.EntityFrameworkCore;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Stores;

/// <summary>
/// A store that keeps JSON documents in rows of the settings table (no table of its own, so no schema step; the rows travel with the encrypted
/// database and its backups). Reading, writing and removing a row was copied into every such store before S4 (code layout report, B15); the
/// keys and their backup parts are listed in <see cref="SettingKeys"/>.
/// </summary>
public abstract class SettingDocumentStoreBase(ConceptDatabase database) : ISettingDocumentStore
{
    /// <summary>The database.</summary>
    protected ConceptDatabase Database { get; } = database;

    /// <summary>The document under <paramref name="key"/> in its own read; <c>null</c> when there is none.</summary>
    protected Task<T?> GetAsync<T>(string key, JsonTypeInfo<T> type, CancellationToken cancellationToken)
        where T : class =>
        Database.ReadAsync<T?>(db => ReadAsync(db, key, type, cancellationToken), cancellationToken);

    /// <summary>
    /// Whether a write of this store is told to the pages that keep settings (<see cref="ConceptDatabase.Writes"/>, 0.1.80 B6a). A cache the
    /// app fills by itself in the background says no.
    /// </summary>
    public virtual bool AnnouncesWrites => true;

    /// <summary>Writes <paramref name="value"/> under <paramref name="key"/> (added or replaced) in its own write.</summary>
    protected async Task SaveAsync<T>(string key, T value, JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(value, type);
        await Database.WriteAsync(db => WriteValueAsync(db, key, json, cancellationToken), cancellationToken).ConfigureAwait(false);
        Announce();
    }

    /// <summary>Removes the row of <paramref name="key"/> in its own write (nothing when there is none).</summary>
    protected async Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        await Database.WriteAsync(db => DeleteAsync(db, key, cancellationToken), cancellationToken).ConfigureAwait(false);
        Announce();
    }

    /// <summary>Tells the pages that keep settings that this store wrote (when it <see cref="AnnouncesWrites"/>).</summary>
    protected void Announce()
    {
        if (AnnouncesWrites)
        {
            Database.Writes.Wrote(this);
        }
    }

    /// <summary>The stored text of <paramref name="key"/>, or <c>null</c>.</summary>
    private protected static async Task<string?> ValueAsync(ConceptDbContext db, string key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var row = await db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, cancellationToken).ConfigureAwait(false);
        return row?.Value;
    }

    /// <summary>The document of <paramref name="key"/> inside a read or write that is already open; <c>null</c> when there is none.</summary>
    private protected static async Task<T?> ReadAsync<T>(ConceptDbContext db, string key, JsonTypeInfo<T> type, CancellationToken cancellationToken)
        where T : class =>
        await ValueAsync(db, key, cancellationToken).ConfigureAwait(false) is { } value ? JsonSerializer.Deserialize(value, type) : null;

    /// <summary>Writes a document inside a write that is already open.</summary>
    private protected static Task WriteAsync<T>(ConceptDbContext db, string key, T value, JsonTypeInfo<T> type, CancellationToken cancellationToken) =>
        WriteValueAsync(db, key, JsonSerializer.Serialize(value, type), cancellationToken);

    /// <summary>Removes a row inside a write that is already open.</summary>
    private protected static Task DeleteAsync(ConceptDbContext db, string key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        return db.Settings.Where(s => s.Key == key).ExecuteDeleteAsync(cancellationToken);
    }

    private static Task WriteValueAsync(ConceptDbContext db, string key, string value, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        return db.UpsertAsync(new SettingRow { Key = key, Value = value }, s => s.Key == key, cancellationToken);
    }
}
