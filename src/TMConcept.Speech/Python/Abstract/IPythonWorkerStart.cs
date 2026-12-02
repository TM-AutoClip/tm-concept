namespace TMConcept.Speech.Python;

/// <summary>How a Python worker is started.</summary>
public interface IPythonWorkerStart
{
    /// <summary>The worker's key.</summary>
    string Key { get; }

    /// <summary>The program.</summary>
    string Program { get; }

    /// <summary>Its arguments.</summary>
    IReadOnlyList<string> Arguments { get; }

    /// <summary>The load request sent first.</summary>
    PythonWorkerRequest Load { get; }
}
