namespace TMConcept.Documents.Web;

/// <summary>The guarded HTTP of documents and research: only the public internet, within time and size limits, one request per host at a time.</summary>
public interface ISafeHttp
{
    /// <summary>Refuses an address whose host is this computer or the local network.</summary>
    void RefuseLocal(Uri address);

    /// <summary>Fetches an address within the limits, following public redirects.</summary>
    Task<WebResponse> GetAsync(Uri address, CancellationToken cancellationToken);

    /// <summary>Posts JSON with headers (never logged); a redirect is refused.</summary>
    Task<WebResponse> PostJsonAsync(Uri address, string json, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken);
}
