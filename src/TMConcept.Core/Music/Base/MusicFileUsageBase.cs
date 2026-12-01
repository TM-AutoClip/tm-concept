using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.DiskSpace;

namespace TMConcept.Core.Music;

/// <summary>
/// <see cref="IMusicFileUsage"/>'s decision and delete: the stored documents (<see cref="StoredDocumentsAsync"/>) are read as JSON and the
/// file name of every full path string in them counts as used (so a new field that names the track keeps it too; no model type is needed to
/// find it). 0.1.76: the name, not the whole path, because a picked track's name is fixed (it comes from the track id) while the data folder
/// can move (portable mode on another drive letter): a stored path of the old place still keeps the track. A document that is not JSON keeps
/// every file and logs a warning. The delete goes through <see cref="IFolderDiscard"/> (only inside the data
/// folder) and only for a file directly inside <see cref="Folder"/> that is not a running download.
/// </summary>
public abstract class MusicFileUsageBase(IFolderDiscard discard, ILogger logger) : IMusicFileUsage
{
    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>The folder of the picked tracks.</summary>
    protected abstract string Folder { get; }

    /// <summary>Every stored JSON document that may name a picked track, each with a short name for the log.</summary>
    protected abstract Task<IReadOnlyList<(string Name, string Json)>> StoredDocumentsAsync(CancellationToken cancellationToken);

    /// <inheritdoc />
    public async Task<bool> InUseAsync(string file, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(file);
        var used = await UsedAsync(cancellationToken).ConfigureAwait(false);
        return used is null || used.Contains(Path.GetFileName(Full(file)));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> UnusedAsync(CancellationToken cancellationToken)
    {
        // No picked track: nothing to decide, the database is not read (a new data folder has none yet).
        var picked = Picked();
        if (picked.Count == 0)
        {
            return [];
        }

        var used = await UsedAsync(cancellationToken).ConfigureAwait(false);
        return used is null ? [] : picked.Where(f => !used.Contains(Path.GetFileName(f))).ToList();
    }

    /// <inheritdoc />
    public async Task<long> DeleteUnusedAsync(IEnumerable<string> files, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(files);
        var candidates = files.Where(f => !string.IsNullOrWhiteSpace(f)).Select(Full).Where(IsPicked).Distinct(PathComparer).ToList();
        if (candidates.Count == 0)
        {
            return 0;
        }

        var used = await UsedAsync(cancellationToken).ConfigureAwait(false);
        return used is null ? 0 : await DeleteAsync(candidates.Where(f => !used.Contains(Path.GetFileName(f))).ToList(), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<long> SweepAsync(DateTimeOffset writtenBefore, CancellationToken cancellationToken)
    {
        var unused = await UnusedAsync(cancellationToken).ConfigureAwait(false);
        return await DeleteAsync(unused.Where(f => File.Exists(f) && File.GetLastWriteTimeUtc(f) < writtenBefore.UtcDateTime).ToList(), cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<long> DeleteAsync(IReadOnlyList<string> files, CancellationToken cancellationToken)
    {
        long freed = 0;
        foreach (var file in files)
        {
            // Gone already (the start-up sweep, a save and the storage page may take the same file): nothing to free, nothing failed.
            if (!File.Exists(file))
            {
                continue;
            }

            try
            {
                var bytes = new FileInfo(file).Length;
                await discard.DiscardAsync(file, cancellationToken).ConfigureAwait(false);
                freed += bytes;
                logger.LogInformation("Openverse track {File} is used by no profile and no video: deleted permanently", Path.GetFileName(file));
            }
            catch (FileNotFoundException)
            {
                // Taken by another clean-up between the check and the delete: freed nothing here.
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                // A player holds it (a preview): it stays; the next start or the storage page takes it.
                logger.LogWarning(ex, "Unused Openverse track {File} could not be deleted; it is tried again at the next start", Path.GetFileName(file));
            }
        }

        return freed;
    }

    /// <summary>The file names of the full paths the stored documents name; null when one of them cannot be read (then every file counts as used).</summary>
    private async Task<HashSet<string>?> UsedAsync(CancellationToken cancellationToken)
    {
        var used = new HashSet<string>(PathComparer);
        foreach (var (name, json) in await StoredDocumentsAsync(cancellationToken).ConfigureAwait(false))
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                continue;
            }

            try
            {
                using var document = JsonDocument.Parse(json);
                Collect(document.RootElement, used);
            }
            catch (JsonException ex)
            {
                logger.LogWarning("{Document} could not be read as JSON ({Error}); every picked Openverse track is kept", name, ex.Message);
                return null;
            }
        }

        return used;
    }

    private static void Collect(JsonElement element, HashSet<string> used)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    Collect(property.Value, used);
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    Collect(item, used);
                }

                break;
            case JsonValueKind.String when element.GetString() is { Length: > 0 } text && Path.IsPathFullyQualified(text):
                used.Add(Path.GetFileName(Full(text)));
                break;
            default:
                break;
        }
    }

    // The folder's own finished tracks (never a running download, never a sub-folder's file).
    private List<string> Picked() => Directory.Exists(Folder)
        ? Directory.EnumerateFiles(Folder).Select(Full).Where(IsPicked).ToList()
        : [];

    private bool IsPicked(string file) =>
        string.Equals(Path.GetDirectoryName(file), Full(Folder), PathComparison) && !file.EndsWith(OpenverseRules.PartExtension, PathComparison);

    private static string Full(string path)
    {
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return path;
        }
    }
}
