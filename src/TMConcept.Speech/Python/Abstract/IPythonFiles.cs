namespace TMConcept.Speech.Python;

/// <summary>The files that come with the app for the Python voices and music families: the worker, its helpers and adapters and the lock files.</summary>
public interface IPythonFiles
{
    /// <summary>The files written to the scripts folder (everything but the lock files).</summary>
    IReadOnlyList<string> Scripts { get; }

    /// <summary>A shipped file's bytes.</summary>
    byte[] Read(string name);

    /// <summary>The lock file of <paramref name="environment"/> for a PyTorch build.</summary>
    string Lock(PythonEnvironment environment, string backend);

    /// <summary>The <c>--exclude-newer</c> moment of the lock file of <paramref name="environment"/> for <paramref name="backend"/>.</summary>
    string ExcludeNewer(PythonEnvironment environment, string backend);

    /// <summary>The <c>--exclude-newer</c> moment named in a lock file's header comments; <see cref="PythonPins.ExcludeNewer"/> when none is.</summary>
    string ExcludeNewerOf(string lockText);

    /// <summary>Whether the app has a lock file of <paramref name="environment"/> for <paramref name="backend"/>.</summary>
    bool HasLock(PythonEnvironment environment, string backend);

    /// <summary>Writes the scripts into <paramref name="folder"/> (each only when its content differs).</summary>
    Task WriteScriptsAsync(string folder, CancellationToken cancellationToken);
}
