using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;
using TMConcept.Storage.Database;

namespace TMConcept.Storage.Backup;

/// <summary>The backup folder and the temporary copies (0.1.88, big classes 3: moved unchanged out of <see cref="BackupService"/>).</summary>
public sealed class BackupFolder(IAppPaths paths, IDatabaseWork databaseWork, ILogger<BackupFolder> logger) : IBackupFolder
{
    /// <inheritdoc />
    public IReadOnlyList<BackupFile> List()
    {
        if (!Directory.Exists(paths.BackupDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(paths.BackupDirectory, "*" + BackupRules.Extension)
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.Name, StringComparer.Ordinal)
            .Select(f => new BackupFile(f.FullName, new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero), f.Length))
            .ToList();
    }

    /// <inheritdoc />
    public void Prune(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);

        // Each kind is its prefix followed by the date (a digit), so "tm-concept-" never takes the manual or change files in.
        bool Kind(string name) => name.Length > prefix.Length && name.StartsWith(prefix, StringComparison.Ordinal) && char.IsAsciiDigit(name[prefix.Length]);
        foreach (var old in List().Where(f => Kind(Path.GetFileName(f.Path))).Skip(BackupRules.Keep))
        {
            try
            {
                File.Delete(old.Path);
            }
            catch (IOException ex)
            {
                logger.LogWarning(ex, "Old backup could not be deleted");
            }
        }
    }

    /// <inheritdoc />
    public string TemporaryFile()
    {
        Directory.CreateDirectory(paths.DataDirectory);
        return Path.Combine(paths.DataDirectory, "backup-" + Guid.NewGuid().ToString("N") + ".tmp");
    }

    /// <inheritdoc />
    public void Delete(string file, string passphrase)
    {
        databaseWork.ReleaseCopy(ConceptDatabase.ConnectionString(file, passphrase));
        try
        {
            File.Delete(file);
        }
        catch (IOException ex)
        {
            // The temporary copy is encrypted; it is only left behind when Windows still holds the file. Logged, not hidden.
            logger.LogWarning(ex, "Temporary backup file could not be deleted");
        }
    }
}
