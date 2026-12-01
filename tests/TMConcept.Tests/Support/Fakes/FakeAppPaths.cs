using TMConcept.Core.Paths;

namespace TMConcept.Tests.Fakes;

/// <summary>The app's folders under <see cref="DataDirectory"/>, as names only: nothing is created or read.</summary>
internal sealed class FakeAppPaths(string folder) : IAppPaths
{
    public string DataDirectory { get; } = folder;

    public string DatabaseFile => Path.Combine(DataDirectory, "concept.db");

    public string KeyFile => Path.Combine(DataDirectory, "key.json");

    public string LogDirectory => Path.Combine(DataDirectory, "logs");

    public string BackupDirectory => Path.Combine(DataDirectory, "backups");

    public string ToolsDirectory => Path.Combine(DataDirectory, "tools");

    public string WorkDirectory => Path.Combine(DataDirectory, "work");

    public string LibraryDirectory => Path.Combine(DataDirectory, "library");
}
