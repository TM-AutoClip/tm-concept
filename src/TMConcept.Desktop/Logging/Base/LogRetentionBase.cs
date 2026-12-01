using System.Security.Cryptography;
using System.Text;

namespace TMConcept.Desktop.Logging;

/// <summary>
/// The sweep of <see cref="ILogRetention"/>: age first (by the name's date, not the write time), then size, oldest day first and within a
/// day by name. Deleting is for good (developer, 1 Dec 2026: program logs past their limit are not user data, no recycle bin). The app and
/// the speech worker sweep the same folder: a named lock per folder (no path in its name) makes them take turns, so neither counts a file the
/// other is deleting. A subclass gives the limits.
/// </summary>
public abstract class LogRetentionBase : ILogRetention
{
    /// <summary>Days a file is kept by the date in its name.</summary>
    protected abstract int KeepDays { get; }

    /// <summary>The most all log files of the folder may take together.</summary>
    protected abstract long MaxTotalBytes { get; }

    /// <inheritdoc />
    public bool Keeps(DateOnly day, DateOnly today) => day >= today.AddDays(-KeepDays);

    /// <inheritdoc />
    public IReadOnlyList<string> Sweep(string directory, DateOnly today, Action<string, Exception> failed)
    {
        ArgumentNullException.ThrowIfNull(failed);
        var deleted = new List<string>();
        if (!Directory.Exists(directory))
        {
            return deleted;
        }

        using var turn = FolderLock(directory);
        var locked = Take(turn);
        try
        {
            var files = new List<(string Path, string Name, DateOnly Day, long Bytes)>();
            foreach (var file in Directory.EnumerateFiles(directory, "*" + LogRules.Extension))
            {
                var name = Path.GetFileName(file);
                if (!LogFileName.TryParse(name, out var day))
                {
                    continue;
                }

                if (!Keeps(day, today))
                {
                    if (Delete(file, name, failed))
                    {
                        deleted.Add(name);
                    }

                    continue;
                }

                files.Add((file, name, day, Length(file)));
            }

            var total = files.Sum(f => f.Bytes);
            foreach (var file in files.Where(f => f.Day < today).OrderBy(f => f.Day).ThenBy(f => f.Name, StringComparer.Ordinal))
            {
                if (total <= MaxTotalBytes)
                {
                    break;
                }

                if (Delete(file.Path, file.Name, failed))
                {
                    deleted.Add(file.Name);
                    total -= file.Bytes;
                }
            }
        }
        finally
        {
            if (locked)
            {
                turn!.ReleaseMutex();
            }
        }

        return deleted;
    }

    /// <summary>The name of the lock the processes sweeping <paramref name="directory"/> share (a hash of the folder, no path in it).</summary>
    internal static string LockName(string directory)
    {
        var full = Path.GetFullPath(directory).TrimEnd('\\', '/');
        var key = OperatingSystem.IsWindows() ? full.ToUpperInvariant() : full;
        return "TMConcept-logsweep-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..16];
    }

    private static bool Delete(string file, string name, Action<string, Exception> failed)
    {
        try
        {
            File.Delete(file);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            failed(name, ex);
            return false;
        }
    }

    /// <summary>The file's size; 0 when it went meanwhile (the other process swept it).</summary>
    private static long Length(string file)
    {
        try
        {
            return new FileInfo(file).Length;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine("A log file's size could not be read: " + ex.Message);
            return 0;
        }
    }

    /// <summary>The folder's lock; null when the system refuses it (then the sweep runs without it, as before).</summary>
    private static Mutex? FolderLock(string directory)
    {
        try
        {
            return new Mutex(false, LockName(directory));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException or PlatformNotSupportedException)
        {
            System.Diagnostics.Debug.WriteLine("The log sweep lock could not be created: " + ex.Message);
            return null;
        }
    }

    /// <summary>Waits at most 2 s for the other process's sweep; a process that died holding the lock leaves it to this one.</summary>
    private static bool Take(Mutex? turn)
    {
        try
        {
            return turn?.WaitOne(TimeSpan.FromSeconds(2)) ?? false;
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }
}
