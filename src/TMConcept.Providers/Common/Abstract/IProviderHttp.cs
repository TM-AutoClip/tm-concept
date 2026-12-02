namespace TMConcept.Providers.Common;

/// <summary>
/// The online providers' HTTP layer: one request with retries and the provider's own error reading, a polled job, a streamed answer, and
/// the error of a failed call (the key is never logged; a failure's detail masks it).
/// </summary>
public interface IProviderHttp : IDisposable
{
    /// <summary>Sends the request <paramref name="create"/> makes (again for each retry) and reads the whole answer.</summary>
    Task<ProviderReply> SendAsync(Func<HttpRequestMessage> create, ProviderCall call, string apiKey, CancellationToken cancellationToken);

    /// <summary>Like <see cref="SendAsync"/> for a status request that is asked again while a job runs.</summary>
    Task<ProviderReply> PollAsync(Func<HttpRequestMessage> create, ProviderCall call, string apiKey, CancellationToken cancellationToken);

    /// <summary>Sends the request and hands every line of the streamed answer to <paramref name="line"/>.</summary>
    Task<StreamReply> StreamAsync(Func<HttpRequestMessage> create, ProviderCall call, string apiKey, Action<string> line,
        CancellationToken cancellationToken);

    /// <summary>The error of a failed call, read with the provider's own error reader.</summary>
    Core.Providers.ProviderException Failure(ProviderCall call, int status, string body, string requestId, string apiKey,
        Core.Chat.ChatUsage? charged = null);
}
