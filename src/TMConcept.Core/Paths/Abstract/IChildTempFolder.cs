namespace TMConcept.Core.Paths;

/// <summary>
/// The temporary folder handed to child processes (<see cref="WorkFolders.ChildTemp"/>, plan L5): one place decides where a Python voice's
/// or a local music model's temporary files go.
/// </summary>
public interface IChildTempFolder
{
    /// <summary>The folder.</summary>
    string Folder { get; }

    /// <summary>The environment variables that send a child's temporary files there (the folder is created first).</summary>
    IReadOnlyDictionary<string, string> Variables();
}
