using TMConcept.Core.Processes;
using TMConcept.Core.Tools;

namespace TMConcept.Engines.Engines;

/// <summary>An engine's pinned npm packages in the tools folder.</summary>
public interface IEnginePackage
{
    /// <summary>The package folder.</summary>
    string Root { get; }

    /// <summary>npm's cache folder.</summary>
    string NpmCache { get; }

    /// <summary>The temp folder of its runs.</summary>
    string TempFolder { get; }

    /// <summary>The package files by name.</summary>
    IReadOnlyDictionary<string, string> Files { get; }

    /// <summary>The SHA-256 of the lock file.</summary>
    string LockSha { get; }

    /// <summary>Whether the packages are installed and the file exists.</summary>
    bool Ready(string relativeFile);

    /// <summary>Writes the package files.</summary>
    void Extract();

    /// <summary>Installs the packages.</summary>
    Task InstallAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken);

    /// <summary>Runs a Node script of the package.</summary>
    Task<ProcessResult> RunNodeAsync(IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken cancellationToken);

    /// <summary>The environment of the package's npm and Node runs.</summary>
    Dictionary<string, string> PackageEnvironment();
}
