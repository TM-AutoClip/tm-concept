namespace TMConcept.Providers.Common;

/// <summary>A failed request as its log line carries it (0.1.77): the operation, how long it took, its headers and its body, masked.</summary>
public interface IFailedRequest
{
    /// <summary>The operation (method and address).</summary>
    string Operation { get; }

    /// <summary>How long it took.</summary>
    long Milliseconds { get; }

    /// <summary>The request headers, masked.</summary>
    string Headers { get; }

    /// <summary>The request body, masked (text only, never media).</summary>
    string Body { get; }
}
