namespace TMConcept.Speech.Python;

/// <summary>The Python worker's answer to one request.</summary>
public interface IPythonWorkerReply
{
    /// <summary>Whether it worked.</summary>
    bool Ok { get; }

    /// <summary>The error code.</summary>
    string Code { get; }

    /// <summary>The error.</summary>
    string Error { get; }

    /// <summary>The device it ran on.</summary>
    string Device { get; }
}
