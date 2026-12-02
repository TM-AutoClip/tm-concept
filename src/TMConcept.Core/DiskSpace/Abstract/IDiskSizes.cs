namespace TMConcept.Core.DiskSpace;

/// <summary>The contract of <see cref="DiskSizes"/>: bytes on disk of folders and files (what cannot be read counts as 0).</summary>
public interface IDiskSizes
{
    /// <summary>The bytes of every file under <paramref name="path"/> (a folder or a file); 0 when it does not exist or cannot be read.</summary>
    long Of(string path);

    /// <summary>The bytes of all of <paramref name="paths"/>.</summary>
    long Of(IEnumerable<string> paths);
}
