using TMConcept.Core.Tools;

namespace TMConcept.Speech.Python;

/// <summary>Installs uv's Python and the voices' environments (only after the user agreed).</summary>
public interface IPythonInstaller
{
    /// <summary>The files that come with the app for the Python voices and music families.</summary>
    IPythonFiles Files { get; }

    /// <summary>The backend of <paramref name="environment"/> on this computer.</summary>
    string Backend(PythonEnvironment environment);

    /// <summary>uv's Python; null when it is not installed.</summary>
    string? Interpreter { get; }

    /// <summary>Whether Python is installed.</summary>
    bool PythonReady { get; }

    /// <summary>Whether <paramref name="environment"/> is installed for this computer.</summary>
    bool EnvironmentReady(PythonEnvironment environment);

    /// <summary>The environment of uv's runs.</summary>
    IReadOnlyDictionary<string, string> UvEnvironment();

    /// <summary>Empties uv's cache; false when it could not.</summary>
    Task<bool> CleanCacheAsync(CancellationToken cancellationToken);

    /// <summary>Installs Python.</summary>
    Task InstallPythonAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken);

    /// <summary>Installs <paramref name="environment"/>.</summary>
    Task InstallEnvironmentAsync(PythonEnvironment environment, IProgress<ToolProgress>? progress, CancellationToken cancellationToken);

    /// <summary>Prunes uv's cache.</summary>
    Task PruneCacheAsync(CancellationToken cancellationToken);
}
