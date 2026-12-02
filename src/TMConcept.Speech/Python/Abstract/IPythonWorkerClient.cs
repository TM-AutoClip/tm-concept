namespace TMConcept.Speech.Python;

/// <summary>Talks to the Python voice worker (one at a time).</summary>
public interface IPythonWorkerClient : IDisposable
{
    /// <summary>The running worker's key; empty when none runs.</summary>
    string RunningKey { get; }

    /// <summary>The running worker's load reply.</summary>
    PythonWorkerReply? Loaded { get; }

    /// <summary>Speaks with the worker of <paramref name="start"/> (started when needed).</summary>
    Task<PythonWorkerReply> SpeakAsync(PythonWorkerStart start, PythonWorkerRequest request, CancellationToken cancellationToken);

    /// <summary>Stops the worker whose key starts with <paramref name="keyPrefix"/>.</summary>
    Task StopAsync(string keyPrefix, CancellationToken cancellationToken);

    /// <summary>Stops the worker when it was idle long enough.</summary>
    bool StopIfIdle();
}
