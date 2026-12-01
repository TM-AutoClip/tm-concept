namespace TMConcept.Core.Paths;

/// <summary>
/// <see cref="IChildTempFolder"/> under the work folder. Python's <c>tempfile</c> reads TMPDIR, TEMP and TMP in that order and skips a folder
/// that does not exist (it would fall back to the system's own), so the folder is created before every start.
/// </summary>
public sealed class ChildTempFolder(IAppPaths paths) : IChildTempFolder
{
    /// <inheritdoc />
    public string Folder => Path.Combine(paths.WorkDirectory, WorkFolders.ChildTemp);

    /// <inheritdoc />
    public IReadOnlyDictionary<string, string> Variables()
    {
        var folder = Folder;
        Directory.CreateDirectory(folder);
        return new Dictionary<string, string>(StringComparer.Ordinal) { ["TEMP"] = folder, ["TMP"] = folder, ["TMPDIR"] = folder };
    }
}
