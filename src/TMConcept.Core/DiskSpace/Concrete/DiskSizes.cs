namespace TMConcept.Core.DiskSpace;

/// <summary>Bytes on disk of folders and files (what cannot be read counts as 0).</summary>
/// <remarks>0.1.88: was a static class (disk work); now a service of the app's container.</remarks>
public sealed class DiskSizes : IDiskSizes
{
    /// <summary>The bytes of every file under <paramref name="path"/> (a folder or a file); 0 when it does not exist or cannot be read.</summary>
    public long Of(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        try
        {
            if (File.Exists(path))
            {
                return new FileInfo(path).Length;
            }

            if (!Directory.Exists(path))
            {
                return 0;
            }

            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
            return new DirectoryInfo(path).EnumerateFiles("*", options).Sum(f => f.Length);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    /// <summary>The bytes of all of <paramref name="paths"/>.</summary>
    public long Of(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return paths.Sum(Of);
    }
}
