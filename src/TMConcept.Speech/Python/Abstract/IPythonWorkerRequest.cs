namespace TMConcept.Speech.Python;

/// <summary>One request to the Python worker.</summary>
public interface IPythonWorkerRequest
{
    /// <summary>The command.</summary>
    string Cmd { get; }

    /// <summary>The text to speak.</summary>
    string? Text { get; }

    /// <summary>The output file.</summary>
    string? Out { get; }
}
