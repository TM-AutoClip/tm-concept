using TMConcept.Core.Paths;

namespace TMConcept.Speech.Python;

/// <summary>Where uv's Python, the voices' environments and models live in the tools folder.</summary>
public interface IPythonLayout
{
    /// <summary>The root folder.</summary>
    string Root { get; }

    /// <summary>The Python folder.</summary>
    string PythonFolder { get; }

    /// <summary>uv's cache folder.</summary>
    string CacheFolder { get; }

    /// <summary>An environment's folder.</summary>
    string EnvironmentFolder(string key);

    /// <summary>An environment's Python.</summary>
    string EnvironmentPython(string key);

    /// <summary>An environment's marker.</summary>
    string EnvironmentMarker(string key);

    /// <summary>A voice model's folder.</summary>
    string ModelFolder(string code);

    /// <summary>The file that names the installed interpreter (written after <c>uv python find</c>).</summary>
    string PythonMarker { get; }

    /// <summary>The scripts the worker runs.</summary>
    string ScriptsFolder { get; }

    /// <summary>The lock files given to uv.</summary>
    string LocksFolder { get; }

    /// <summary>The folder libraries write their settings and caches to (instead of the user's home).</summary>
    string HomeFolder { get; }

    /// <summary>The temporary folder of the Python processes (TEMP / TMP / TMPDIR; plan L5, 1 Dec 2026).</summary>
    IChildTempFolder Temp { get; }
}
