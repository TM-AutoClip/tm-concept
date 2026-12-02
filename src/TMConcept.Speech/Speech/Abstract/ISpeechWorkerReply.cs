namespace TMConcept.Speech.Speech;

/// <summary>The speech worker's answer to one request.</summary>
public interface ISpeechWorkerReply
{
    /// <summary>Whether it worked.</summary>
    bool Ok { get; }

    /// <summary>The audio's length.</summary>
    long DurationMs { get; }

    /// <summary>The error code.</summary>
    string Code { get; }

    /// <summary>The error.</summary>
    string Error { get; }
}
