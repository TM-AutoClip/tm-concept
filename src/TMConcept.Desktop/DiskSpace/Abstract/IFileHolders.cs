namespace TMConcept.Desktop.DiskSpace;

/// <summary>
/// Which running programs hold files open (2 Dec 2026: a delete that could not finish names the program that keeps its files, so the user
/// knows what to close; the developer saw only "Access is denied"). Only asked after a delete failed; an empty answer means nobody is known.
/// </summary>
public interface IFileHolders
{
    /// <summary>The programs that hold any of <paramref name="files"/> open, as "name.exe (pid N)"; empty when none is known.</summary>
    IReadOnlyList<string> Holding(IReadOnlyCollection<string> files);
}
