using System.Diagnostics;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;

namespace TMConcept.Desktop.DiskSpace;

/// <summary>
/// Deletes a folder or file for good (every delete of the app goes this way since 0.1.28, after the user confirmed it). 2 Dec 2026 (the
/// developer could not use the app: "Reinstall from scratch" stopped at "Access to the path 'cpython-3.11-windows-x86_64-none' is denied",
/// every start downloaded the components again): the folder is walked here instead of <see cref="Directory.Delete(string, bool)"/>.
/// <list type="bullet">
/// <item>A link (uv's Python keeps <c>cpython-3.11-…</c> as a junction to <c>cpython-3.11.18-…</c>) is removed itself and never followed:
/// .NET's recursive delete first asks Windows to unmount a junction as if it were a volume, which is refused with "access denied" while its
/// target is there; a link that points out of the folder never takes anything outside with it.</item>
/// <item>The read-only mark is taken off files and folders before they are deleted.</item>
/// <item>One entry that cannot go does not stop the rest: everything else is deleted, then the remainder is tried again (four passes, about
/// 1.75 s: a virus scanner or a worker that just ended lets go of its files a moment later).</item>
/// <item>What is still left after the last pass fails with the first path, the reason and the programs that hold the files
/// (<see cref="IFileHolders"/>), so the user knows what to close.</item>
/// </list>
/// The bytes deleted so far go to the progress (at most every <see cref="ReportEvery"/>, and once at the end); a cancel stops between two entries (what went stays gone).
/// </summary>
public sealed class PermanentDiscard(IAppPaths paths, IFileHolders holders, ILogger<PermanentDiscard> logger) : FolderDiscardBase(paths, logger)
{
    /// <summary>The passes over what is left.</summary>
    public const int Passes = 4;

    /// <summary>The wait before the second pass (doubled before each next one).</summary>
    public static readonly TimeSpan FirstWait = TimeSpan.FromMilliseconds(250);

    /// <summary>The shortest time between two progress reports of the bytes deleted (the last count always goes at the end).</summary>
    public static readonly TimeSpan ReportEvery = TimeSpan.FromMilliseconds(100);

    /// <inheritdoc />
    protected override Task TakeAsync(string path, IProgress<long>? deletedBytes, CancellationToken cancellationToken) => Task.Run(async () =>
    {
        // 2 Dec 2026 review: a components folder holds some 10^5 files; one report per file flooded the UI thread's queue. At most one report per
        // ReportEvery, and the last count always goes when the delete ends (done, failed or cancelled).
        long deleted = 0;
        long reported = -1;
        var since = Stopwatch.StartNew();
        void Report()
        {
            if (deleted != reported)
            {
                reported = deleted;
                deletedBytes?.Report(deleted);
            }
        }

        void Count(long bytes)
        {
            deleted += bytes;
            if (since.Elapsed >= ReportEvery)
            {
                since.Restart();
                Report();
            }
        }

        try
        {
            var wait = FirstWait;
            for (var pass = 1; ; pass++)
            {
                var failures = new List<(string Path, Exception Error)>();
                Delete(path, failures, Count, cancellationToken);
                if (failures.Count == 0)
                {
                    return;
                }

                if (pass == Passes)
                {
                    throw Failure(path, failures);
                }

                Logger.LogInformation("{Count} entr(ies) of {Path} could not be deleted yet (first: {First}: {Reason}); pass {Pass} of {Passes} in {Wait} ms",
                    failures.Count, Path.GetFileName(path), Path.GetFileName(failures[0].Path), failures[0].Error.Message, pass + 1, Passes, wait.TotalMilliseconds);
                await Task.Delay(wait, cancellationToken).ConfigureAwait(false);
                wait *= 2;
            }
        }
        finally
        {
            Report();
        }
    }, cancellationToken);

    /// <summary>Deletes <paramref name="path"/> (a file, a link or a folder with everything in it); what cannot go is added to <paramref name="failures"/>.</summary>
    private static void Delete(string path, List<(string Path, Exception Error)> failures, Action<long> count, CancellationToken cancellationToken)
    {
        FileSystemInfo entry = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
        if (!entry.Exists && entry.LinkTarget is null)
        {
            return;
        }

        Remove(entry, failures, count, cancellationToken);
    }

    private static void Remove(FileSystemInfo entry, List<(string Path, Exception Error)> failures, Action<long> count, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var attributes = entry.Attributes;
            if (attributes.HasFlag(FileAttributes.ReadOnly))
            {
                entry.Attributes = attributes & ~FileAttributes.ReadOnly;
            }

            if (entry is not DirectoryInfo folder)
            {
                var bytes = attributes.HasFlag(FileAttributes.ReparsePoint) ? 0 : ((FileInfo)entry).Length;
                entry.Delete();
                count(bytes);
                return;
            }

            // A link to a folder (a junction, a symbolic link): only the link goes, its target is never entered.
            if (!attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                foreach (var child in folder.EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, RecurseSubdirectories = false }))
                {
                    Remove(child, failures, count, cancellationToken);
                }
            }

            folder.Delete(recursive: false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A folder that still holds an entry that could not go fails too; only the first cause is worth naming.
            if (!(entry is DirectoryInfo && failures.Any(f => f.Path.StartsWith(entry.FullName + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))))
            {
                failures.Add((entry.FullName, ex));
            }
        }
    }

    /// <summary>The error of a delete that left something behind: how many, the first one with its reason, and who holds the files.</summary>
    private IOException Failure(string path, List<(string Path, Exception Error)> failures)
    {
        var first = failures[0];
        var files = failures.Select(f => f.Path).Where(File.Exists).ToList();
        var held = holders.Holding(files);
        var name = Path.GetRelativePath(Path.GetDirectoryName(path) ?? path, first.Path);
        var message = failures.Count == 1
            ? $"'{name}' could not be deleted: {first.Error.Message}"
            : $"{failures.Count} entries could not be deleted, the first is '{name}': {first.Error.Message}";
        if (held.Count > 0)
        {
            message += " Held open by: " + string.Join(", ", held) + ".";
        }

        Logger.LogWarning(first.Error, "{Path}: {Count} entr(ies) left after {Passes} passes; held open by {Holders}", Path.GetFileName(path), failures.Count, Passes,
            held.Count > 0 ? string.Join(", ", held) : "no known program");
        return new IOException(message, first.Error);
    }
}
