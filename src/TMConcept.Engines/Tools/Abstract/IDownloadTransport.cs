namespace TMConcept.Engines.Tools;

/// <summary>Where a download's HTTP handler comes from (the network, or a test's).</summary>
public interface IDownloadTransport
{
    /// <summary>Makes a new handler.</summary>
    Func<HttpMessageHandler> CreateHandler { get; }
}
