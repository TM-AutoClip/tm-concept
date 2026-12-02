using System.Collections.Concurrent;
using Microsoft.Data.Sqlite;

namespace TMConcept.Storage.Database;

/// <summary>SQLite's side of <see cref="IDatabaseWork"/>: one writer gate per file (full path, case ignored) and Microsoft.Data.Sqlite's pool.</summary>
public sealed class DatabaseWork : DatabaseWorkBase
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _writers = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override SemaphoreSlim Writer(string file) => _writers.GetOrAdd(Path.GetFullPath(file), static _ => new SemaphoreSlim(1, 1));

    /// <inheritdoc />
    public override void ReleaseCopy(string connectionString)
    {
        using var copy = new SqliteConnection(connectionString);
        SqliteConnection.ClearPool(copy);
    }

    /// <inheritdoc />
    public override bool ReleaseFiles(string? file = null)
    {
        SqliteConnection.ClearAllPools();
        if (file is null || !File.Exists(file))
        {
            return true;
        }

        try
        {
            using var alone = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
