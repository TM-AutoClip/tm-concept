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
}
