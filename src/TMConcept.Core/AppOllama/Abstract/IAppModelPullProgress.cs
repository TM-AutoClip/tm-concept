namespace TMConcept.Core.AppOllama;

/// <summary>The read side of <see cref="AppModelPullProgress"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAppModelPullProgress
{
    /// <summary>The status text (<c>pulling manifest</c>, <c>pulling &lt;digest&gt;</c>, <c>verifying sha256 digest</c>, <c>success</c>).</summary>
    string Status { get; }

    /// <summary>The layer the line is about (empty for a status line).</summary>
    string Digest { get; }

    /// <summary>Bytes of that layer (0 = not said).</summary>
    long Total { get; }

    /// <summary>Bytes of that layer received so far (0 = not said).</summary>
    long Completed { get; }

    /// <summary>The error Ollama sent (empty = none).</summary>
    string Error { get; }

    /// <summary>Whether this is the closing <c>success</c> line.</summary>
    bool Success { get; }
}
