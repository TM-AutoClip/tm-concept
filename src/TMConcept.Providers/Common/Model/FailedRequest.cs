namespace TMConcept.Providers.Common;

/// <summary>
/// A failed request as its log line describes it (0.1.77): the method, path and model (<paramref name="Operation"/>), the time it took, the
/// allowed waiting and limit headers of the answer and the request body as written (masked, cut, no media).
/// </summary>
public sealed record FailedRequest(string Operation, long Milliseconds, string Headers, string Body) : IFailedRequest;
