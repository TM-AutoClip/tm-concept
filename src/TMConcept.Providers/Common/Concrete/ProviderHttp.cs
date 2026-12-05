using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Providers;
using TMConcept.Core.Security;

namespace TMConcept.Providers.Common;

/// <summary>
/// Sends provider requests with the shared rules: one retry after a 429 when the provider asks to wait at most a minute; network and
/// timeout errors become <see cref="ProviderException"/>; a long answer is read line by line as it streams (<see cref="StreamAsync"/>); a
/// failed answer becomes one with a code by status and a short detail where the key and anything key-like are masked. The key is never logged.
/// A request made with a <see cref="ProviderCall"/> (1 Dec 2026, plan "gelistirici-todo-concept-plani" G2-G5) logs its model, reads the
/// request id from the provider's own headers and the error detail with the provider's reader; a failed answer's line carries the
/// waiting and limit headers (<see cref="ProviderHeaders.LimitPrefixes"/>). A request made with a bare name uses the common ones; those
/// overloads are internal (local servers, the token and price addresses), so a provider's own request cannot bypass its reader and headers.
/// 0.1.77: a failed request's line carries everything needed to understand it (provider, model, path, status, error kind, request id, time,
/// the allowed headers, the answer and the request body, both masked and cut to <see cref="ProviderErrorLog"/>'s sizes) and is written only on
/// a failure (a network error or a timeout carries the request body too). Pictures never: a request with images writes "N images, X KB".
/// </summary>
public sealed partial class ProviderHttp(ProviderTransport transport, ILogger<ProviderHttp> logger) : IProviderHttp
{
    private static readonly TimeSpan MaxRetryAfter = TimeSpan.FromSeconds(60);
    private static readonly IProviderErrorReader StandardErrors = new StandardErrorReader();
    private readonly HttpClient _http = new(transport.CreateHandler(), disposeHandler: true) { Timeout = transport.Timeout };

    /// <summary>A call of <paramref name="providerName"/> without a model, with the common request id headers and error shapes.</summary>
    internal static ProviderCall Named(string providerName) => new(providerName, string.Empty, ProviderHeaders.RequestIdDefaults, StandardErrors);

    /// <summary>Sends; <paramref name="create"/> builds a new request for every try.</summary>
    internal Task<ProviderReply> SendAsync(Func<HttpRequestMessage> create, string providerName, string apiKey, CancellationToken cancellationToken) =>
        SendAsync(create, Named(providerName), apiKey, logSuccess: true, cancellationToken);

    /// <summary>Sends for <paramref name="call"/>; <paramref name="create"/> builds a new request for every try.</summary>
    public Task<ProviderReply> SendAsync(Func<HttpRequestMessage> create, ProviderCall call, string apiKey, CancellationToken cancellationToken) =>
        SendAsync(create, call, apiKey, logSuccess: true, cancellationToken);

    /// <summary>
    /// Sends a status poll (one a second while a job waits): a successful answer is not logged, the caller writes one line for the whole
    /// wait; a failure is logged as for <see cref="SendAsync(Func{HttpRequestMessage}, string, string, CancellationToken)"/>.
    /// </summary>
    internal Task<ProviderReply> PollAsync(Func<HttpRequestMessage> create, string providerName, string apiKey, CancellationToken cancellationToken) =>
        SendAsync(create, Named(providerName), apiKey, logSuccess: false, cancellationToken);

    /// <summary>A status poll for <paramref name="call"/> (see <see cref="PollAsync(Func{HttpRequestMessage}, string, string, CancellationToken)"/>).</summary>
    public Task<ProviderReply> PollAsync(Func<HttpRequestMessage> create, ProviderCall call, string apiKey, CancellationToken cancellationToken) =>
        SendAsync(create, call, apiKey, logSuccess: false, cancellationToken);

    /// <summary>
    /// Sends a streamed request (server-sent events) and hands every line of the answer to <paramref name="line"/> as it arrives, so a long
    /// answer is never cut by one fixed time limit: the answer must start within <see cref="ProviderTransport.Timeout"/>, then a silence
    /// longer than <see cref="ProviderTransport.StreamIdle"/> or a whole answer longer than <see cref="ProviderTransport.StreamLimit"/> ends it
    /// with <c>timeout</c>, a broken connection with <c>network</c> (both carry the request id; the caller adds the usage it has read). A
    /// failed status is read whole and handled as in <see cref="SendAsync(Func{HttpRequestMessage}, string, string, CancellationToken)"/>.
    /// </summary>
    internal Task<StreamReply> StreamAsync(Func<HttpRequestMessage> create, string providerName, string apiKey, Action<string> line,
        CancellationToken cancellationToken) => StreamAsync(create, Named(providerName), apiKey, line, cancellationToken);

    /// <summary>
    /// A streamed request for <paramref name="call"/> (see
    /// <see cref="StreamAsync(Func{HttpRequestMessage}, string, string, Action{string}, CancellationToken)"/>).
    /// </summary>
    public async Task<StreamReply> StreamAsync(Func<HttpRequestMessage> create, ProviderCall call, string apiKey, Action<string> line,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(line);
        var providerName = call.Provider;
        var (request, response, requestId, operation, watch) = await OpenAsync(create, call, apiKey, HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        using (request)
        using (response)
        {
            long characters = 0;
            long first = -1;
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            try
            {
                await using var body = await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false);
                using var reader = new StreamReader(body, System.Text.Encoding.UTF8);
                while (true)
                {
                    // One timer for both limits: the silence allowed now, but never past the end of the whole answer's time.
                    var left = transport.StreamLimit - watch.Elapsed;
                    limit.CancelAfter(left >= transport.StreamIdle ? transport.StreamIdle : left > TimeSpan.Zero ? left : TimeSpan.FromMilliseconds(1));
                    var text = await reader.ReadLineAsync(limit.Token).ConfigureAwait(false);
                    if (text is null)
                    {
                        break;
                    }

                    if (first < 0)
                    {
                        first = watch.ElapsedMilliseconds;
                    }

                    characters += text.Length + 1;
                    line(text);
                }
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("{Provider} {Operation}: the stream stopped after {Ms} ms ({Kilobytes} KB read, request {RequestId})", providerName, operation,
                    watch.ElapsedMilliseconds, characters / 1024, requestId.Length > 0 ? requestId : "-");
                throw new ProviderException($"{providerName} stopped sending the answer.", ex) { Code = "timeout", RequestId = requestId };
            }
            catch (Exception ex) when (ex is IOException or HttpRequestException)
            {
                logger.LogWarning(ex, "{Provider} {Operation}: the stream broke after {Ms} ms ({Kilobytes} KB read, request {RequestId})", providerName, operation,
                    watch.ElapsedMilliseconds, characters / 1024, requestId.Length > 0 ? requestId : "-");
                throw new ProviderException($"{providerName}: the connection broke during the answer.", ex) { Code = "network", RequestId = requestId };
            }

            logger.LogInformation("{Provider} {Operation}: HTTP {Status} streamed in {Ms} ms (first line after {First} ms, {Kilobytes} KB, request {RequestId})",
                providerName, operation, (int)response.StatusCode, watch.ElapsedMilliseconds, first, characters / 1024, requestId.Length > 0 ? requestId : "-");
            return new StreamReply(requestId, characters, first, response.Content.Headers.ContentType?.MediaType ?? string.Empty);
        }
    }

    private async Task<ProviderReply> SendAsync(Func<HttpRequestMessage> create, ProviderCall call, string apiKey, bool logSuccess,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);
        var providerName = call.Provider;
        var (request, response, requestId, operation, watch) = await OpenAsync(create, call, apiKey, HttpCompletionOption.ResponseContentRead,
            cancellationToken).ConfigureAwait(false);
        using (request)
        using (response)
        {
            var body = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            if (logSuccess)
            {
                logger.LogInformation("{Provider} {Operation}: HTTP {Status} in {Ms} ms ({Kilobytes} KB, request {RequestId})", providerName, operation,
                    (int)response.StatusCode, watch.ElapsedMilliseconds, body.Length / 1024, requestId.Length > 0 ? requestId : "-");
            }

            return new ProviderReply(body, response.Content.Headers.ContentType?.MediaType ?? string.Empty, requestId);
        }
    }

    /// <summary>
    /// Sends until a successful status (one retry after a 429 when the provider asks to wait at most a minute) and returns the open response
    /// with its request (the caller disposes both); a failed status, a network error and a timeout become a <see cref="ProviderException"/>.
    /// </summary>
    private async Task<(HttpRequestMessage Request, HttpResponseMessage Response, string RequestId, string Operation, Stopwatch Watch)> OpenAsync(
        Func<HttpRequestMessage> create, ProviderCall call, string apiKey, HttpCompletionOption completion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(create);
        var providerName = call.Provider;
        for (var attempt = 1; ; attempt++)
        {
            var request = create();

            // The model goes into every line of the call (G4): the path alone did not tell which of a provider's models failed.
            var operation = request.Method + " " + (request.RequestUri?.AbsolutePath ?? string.Empty)
                + (call.Model.Length > 0 ? " [" + call.Model + "]" : string.Empty);
            var watch = Stopwatch.StartNew();
            HttpResponseMessage response;
            try
            {
                response = await _http.SendAsync(request, completion, cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                var sent = await RequestBodyAsync(request, call, apiKey).ConfigureAwait(false);
                request.Dispose();
                logger.LogWarning(ex, "{Provider} {Operation}: network error after {Ms} ms; sent: {Sent}", providerName, operation, watch.ElapsedMilliseconds, sent);
                throw new ProviderException($"{providerName} could not be reached.", ex) { Code = "network" };
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                var sent = await RequestBodyAsync(request, call, apiKey).ConfigureAwait(false);
                request.Dispose();
                logger.LogWarning("{Provider} {Operation}: the request timed out after {Ms} ms; sent: {Sent}", providerName, operation, watch.ElapsedMilliseconds,
                    sent);
                throw new ProviderException($"{providerName} did not answer in time.", ex) { Code = "timeout" };
            }
            catch
            {
                request.Dispose();
                throw;
            }

            var requestId = RequestId(response, call.RequestIdHeaders);
            if (response.IsSuccessStatusCode)
            {
                return (request, response, requestId, operation, watch);
            }

            using (request)
            using (response)
            {
                var body = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                var wait = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(5);
                var limits = Limits(response);
                if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt == 1 && wait <= MaxRetryAfter)
                {
                    logger.LogWarning("{Provider} {Operation}: HTTP 429 after {Ms} ms, retrying once in {Seconds} s (headers: {Limits})", providerName,
                        operation, watch.ElapsedMilliseconds, wait.TotalSeconds, limits);
                    await transport.Delay(wait, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                var failed = new FailedRequest(operation, watch.ElapsedMilliseconds, limits,
                    await RequestBodyAsync(request, call, apiKey).ConfigureAwait(false));
                throw Failure(call, (int)response.StatusCode, System.Text.Encoding.UTF8.GetString(body), requestId, apiKey, null, failed);
            }
        }
    }

    /// <summary>
    /// A failed answer as an exception (also used for errors reported inside a stream or inside a 200 body); <paramref name="charged"/> is
    /// the usage the provider already billed, when the failing answer reported one.
    /// </summary>
    internal ProviderException Failure(string providerName, int status, string body, string requestId, string apiKey, Core.Chat.ChatUsage? charged = null) =>
        Failure(Named(providerName), status, body, requestId, apiKey, charged);

    /// <summary>A failed answer of <paramref name="call"/>: its model on the log line, its provider's error reader (see the other overload).</summary>
    public ProviderException Failure(ProviderCall call, int status, string body, string requestId, string apiKey, Core.Chat.ChatUsage? charged = null) =>
        Failure(call, status, body, requestId, apiKey, charged, null);

    /// <summary>
    /// A failed answer; <paramref name="failed"/> (the request this class sent and saw fail) adds its path, time, headers and body to the line.
    /// </summary>
    private ProviderException Failure(ProviderCall call, int status, string body, string requestId, string apiKey, Core.Chat.ChatUsage? charged,
        FailedRequest? failed)
    {
        ArgumentNullException.ThrowIfNull(call);
        var providerName = call.Provider;
        var detail = Redactor.Redact(call.Errors.Detail(body), [apiKey]);
        if (detail.Length > 300)
        {
            detail = detail[..300] + "…";
        }

        // Plan 0.1.98: a provider whose body names the failure better than its status (the Gemini API) gives the code itself.
        var code = call.Errors.Code(status, body) ?? status switch
        {
            400 when detail.Contains("credit balance", StringComparison.OrdinalIgnoreCase) => "billing",
            400 => "bad_request",
            401 => "auth",
            402 => "billing",
            403 => "forbidden",
            // Plan 0.1.95: the model exists but this account cannot reach it (NVIDIA and others answer 404 "Function … Not found for account");
            // the model is greyed for the key that was used instead of being called "not found".
            404 when detail.Contains("not found for account", StringComparison.OrdinalIgnoreCase) => "no_access",
            404 => "model",
            413 => "too_large",
            // Plan 0.1.96: a provider with a fixed limit names its own code (NVIDIA's trial: 40 requests a minute).
            429 => call.RateCode,
            >= 500 => "busy",
            _ => "http",
        };
        var answer = call.SensitiveBody ? ProviderErrorLog.LeftOut : Text(body, ProviderErrorLog.AnswerMaxBytes, apiKey);
        if (failed is null)
        {
            // An error inside a stream or a 200 body: the caller saw it, not this class; no path, time or request body here.
            logger.LogWarning("{Provider} {Model}: HTTP {Status} ({Code}), request {RequestId}: {Detail}; answer: {Answer}", providerName,
                call.Model.Length > 0 ? call.Model : "-", status, code, requestId.Length > 0 ? requestId : "-", detail, answer);
        }
        else
        {
            logger.LogWarning("{Provider} {Model}: HTTP {Status} ({Code}) on {Operation} in {Ms} ms, request {RequestId}, headers: {Limits}: {Detail}; answer: {Answer}; sent: {Sent}",
                providerName, call.Model.Length > 0 ? call.Model : "-", status, code, failed.Operation, failed.Milliseconds, requestId.Length > 0 ? requestId : "-",
                failed.Headers, detail, answer, failed.Body);
        }

        return new ProviderException($"{providerName}: HTTP {status}. {detail}".Trim())
        {
            Code = code,
            Status = status,
            RequestId = requestId,
            ChargedUsage = charged is { Prompt: > 0 } or { Output: > 0 } ? charged : null,
        };
    }

    /// <inheritdoc />
    public void Dispose() => _http.Dispose();

    private static string RequestId(HttpResponseMessage response, IReadOnlyList<string> names)
    {
        foreach (var name in names)
        {
            if (response.Headers.TryGetValues(name, out var values))
            {
                return values.FirstOrDefault() ?? string.Empty;
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// The waiting and limit headers of a failed answer as "name=value" pairs (G3: a 429 or a 5xx said nothing about how long to wait or
    /// which limit was hit); "-" when there are none. Only names that start like <see cref="ProviderHeaders.LimitPrefixes"/>, values cut and
    /// masked all the same.
    /// </summary>
    private static string Limits(HttpResponseMessage response)
    {
        var pairs = response.Headers.Concat(response.Content.Headers)
            .Where(h => ProviderHeaders.LimitPrefixes.Any(p => h.Key.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            .Take(ProviderHeaders.LimitCountMax)
            .Select(h => h.Key.ToLowerInvariant() + "=" + Cut(string.Join(",", h.Value)))
            .ToList();
        return pairs.Count == 0 ? "-" : Redactor.Redact(string.Join(" ", pairs));
    }

    /// <summary>
    /// A failed request's body as its log line writes it: "N images, X KB" for a request with images, the type and size for a body that is not
    /// text, else the text with every base64 run written as its size, masked (the key, anything key-like, an OAuth code) and cut.
    /// </summary>
    private static async Task<string> RequestBodyAsync(HttpRequestMessage request, ProviderCall call, string apiKey)
    {
        if (call.SensitiveBody)
        {
            // Plan 0.1.97: a sign-in's key exchange ({"code", "code_verifier"}) is never written, not even masked.
            return ProviderErrorLog.LeftOut;
        }

        if (call.ImageCount > 0)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{call.ImageCount} images, {Math.Max(1, call.ImageBytes / 1024)} KB (not written)");
        }

        if (request.Content is not { } content)
        {
            return "-";
        }

        var type = content.Headers.ContentType?.MediaType ?? string.Empty;
        if (!IsText(type))
        {
            return (type.Length > 0 ? type : "binary") + ", "
                + (content.Headers.ContentLength is { } length ? (length / 1024).ToString(CultureInfo.InvariantCulture) + " KB" : "size unknown")
                + " (not written)";
        }

        try
        {
            return Text(await content.ReadAsStringAsync().ConfigureAwait(false), ProviderErrorLog.RequestBodyMaxBytes, apiKey);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException or HttpRequestException or IOException)
        {
            // A body that can be read only once (a stream) is gone: the line says so instead of failing the error itself.
            return "unreadable (" + ex.GetType().Name + ")";
        }
    }

    /// <summary>A text body for a log line: base64 runs as their size, a JSON "code" field masked, everything else masked and cut, on one line.</summary>
    private static string Text(string body, int maxBytes, string apiKey)
    {
        if (string.IsNullOrEmpty(body))
        {
            return "-";
        }

        var text = DataAddress().Replace(body, Base64Size);
        text = Base64Run().Replace(text, Base64Size);
        // The error reader keeps a JSON "code" (the error's kind, in the detail above); in a whole body it may be an OAuth code (a sign-in).
        text = JsonCode().Replace(text, m => m.Groups[1].Value + "\"***\"");
        return Redactor.Excerpt(text, maxBytes, [apiKey]).ReplaceLineEndings(" ");
    }

    private static string Base64Size(Match m) =>
        "<base64, " + (m.Length * 3L / 4 / 1024).ToString(CultureInfo.InvariantCulture) + " KB>";

    private static bool IsText(string type) =>
        type.StartsWith("text/", StringComparison.OrdinalIgnoreCase) || type.EndsWith("+json", StringComparison.OrdinalIgnoreCase)
        || ProviderErrorLog.TextTypes.Contains(type, StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex(@"data:[A-Za-z0-9.+-]+/[A-Za-z0-9.+-]+;base64,[A-Za-z0-9+/=]+")]
    private static partial Regex DataAddress();

    // ProviderErrorLog.Base64RunMin (256) characters of the base64 alphabet: no word, key or sentence is that long without a space.
    [GeneratedRegex(@"[A-Za-z0-9+/]{256,}={0,2}")]
    private static partial Regex Base64Run();

    [GeneratedRegex(@"(""code""\s*:\s*)""[^""]*""")]
    private static partial Regex JsonCode();

    private static string Cut(string value) =>
        value.Length > ProviderHeaders.LimitValueMax ? value[..ProviderHeaders.LimitValueMax] + "…" : value;
}
