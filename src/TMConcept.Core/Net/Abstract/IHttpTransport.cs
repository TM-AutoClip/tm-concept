namespace TMConcept.Core.Net;

/// <summary>
/// How an area of the app reaches the network (0.1.83, code layout): it makes the HTTP handler its clients run on. The app gives each area
/// its own (time limits, redirects, proxies, pooled connections); tests give one that answers from memory, so nothing leaves the computer.
/// </summary>
public interface IHttpTransport
{
    /// <summary>Makes a new handler (the client that takes it disposes it).</summary>
    Func<HttpMessageHandler> CreateHandler { get; }
}
