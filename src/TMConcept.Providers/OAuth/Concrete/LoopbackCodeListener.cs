using System.Net;
using System.Net.Sockets;
using System.Text;

namespace TMConcept.Providers.OAuth;

/// <summary>
/// The one-time local address of a sign-in: listens on the loopback address on a free port the system picks (never on another interface),
/// takes the first answer that carries <c>code</c>, <c>state</c> or <c>error</c> for the root path, shows the browser a short page and
/// closes. A plain TCP listener (HttpListener needs a URL reservation for 127.0.0.1 on Windows). An answer with another state ends the
/// sign-in with <c>state</c> (it was not this sign-in's); a request for another path (the browser's icon) gets 404 and the listener waits
/// on. Each connection is read apart, so a browser connection that sends nothing does not hold up the real answer.
/// <para>Plan 0.1.95 (shared by every sign-in, moved from GoogleAuth): the answer may come to <c>127.0.0.1</c> or to <c>localhost</c>
/// (<see cref="LocalhostRedirectUri"/>; a browser may reach that name over IPv6, so the same port is also taken on <c>::1</c> when the
/// system has it). A request whose Host header names neither (another site pointing its name at this computer) gets 404.</para>
/// <para>Plan 0.1.97: the query is read by <see cref="IRedirectQuery"/> (the same reader as a pasted address); listeners come from
/// <see cref="ILoopbackListenerFactory"/>.</para>
/// </summary>
public sealed class LoopbackCodeListener : ILoopbackCodeListener
{
    private const int MaxRequestBytes = 16 * 1024;

    // Ports tried until one is free on both loopback addresses (the IPv6 one may be taken by another program); then IPv4 alone.
    private const int PortAttempts = 8;
    private static readonly TimeSpan ReadLimit = TimeSpan.FromSeconds(10);

    private readonly IReadOnlyList<TcpListener> _listeners;
    private readonly LoopbackPages _pages;
    private readonly IRedirectQuery _query;
    private readonly bool _refusalWithoutState;
    private int _stopped;

    /// <summary>
    /// Starts listening. <paramref name="refusalWithoutState"/>: the provider sends no state back when the user refuses (OpenRouter), so an
    /// answer without state and without code ends the wait as a refusal; a code is still taken only with this sign-in's state.
    /// </summary>
    public LoopbackCodeListener(IRedirectQuery query, LoopbackPages pages, bool refusalWithoutState = false)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(pages);
        _query = query;
        _pages = pages;
        _refusalWithoutState = refusalWithoutState;
        _listeners = Bind();
        Port = ((IPEndPoint)_listeners[0].LocalEndpoint).Port;
    }

    /// <summary>The port.</summary>
    public int Port { get; }

    /// <summary>The redirect address registered with the sign-in (and sent again with the code exchange).</summary>
    public Uri RedirectUri => new("http://127.0.0.1:" + Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/");

    /// <summary>The same address by the loopback name, for a sign-in that allows only <c>localhost</c>.</summary>
    public Uri LocalhostRedirectUri => new("http://localhost:" + Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/");

    /// <summary>Whether the listener is closed.</summary>
    public bool Stopped => Volatile.Read(ref _stopped) == 1;

    /// <summary>
    /// Waits for the code of the sign-in with <paramref name="state"/>; the listener is closed when this ends (a code, a refusal, a wrong
    /// state or the cancellation).
    /// </summary>
    public async Task<string> WaitForCodeAsync(string state, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(state);
        var done = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await using var registration = cancellationToken.Register(() => done.TrySetCanceled(cancellationToken)).ConfigureAwait(false);
        var accepting = AcceptAsync(state, done, stop.Token);
        try
        {
            return await done.Task.ConfigureAwait(false);
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
            Stop();
            try
            {
                await accepting.ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                // The accept loop ends with the closed listener.
            }
        }
    }

    /// <inheritdoc />
    public void Dispose() => Stop();

    /// <summary>A free port on 127.0.0.1, also taken on ::1 when the system has IPv6 and the port is free there.</summary>
    private static List<TcpListener> Bind()
    {
        for (var attempt = 0; attempt < PortAttempts; attempt++)
        {
            var v4 = new TcpListener(IPAddress.Loopback, 0);
            v4.Start();
            if (!Socket.OSSupportsIPv6)
            {
                return [v4];
            }

            var v6 = new TcpListener(IPAddress.IPv6Loopback, ((IPEndPoint)v4.LocalEndpoint).Port);
            try
            {
                v6.Start();
                return [v4, v6];
            }
            catch (SocketException)
            {
                v6.Dispose();
                v4.Stop();
                v4.Dispose();
            }
        }

        // No port was free on both: the name localhost still reaches 127.0.0.1 (browsers try IPv4 after IPv6).
        var only = new TcpListener(IPAddress.Loopback, 0);
        only.Start();
        return [only];
    }

    private void Stop()
    {
        if (Interlocked.Exchange(ref _stopped, 1) == 0)
        {
            foreach (var listener in _listeners)
            {
                listener.Stop();
                listener.Dispose();
            }
        }
    }

    private Task AcceptAsync(string state, TaskCompletionSource<string> done, CancellationToken cancellationToken) =>
        Task.WhenAll(_listeners.Select(l => AcceptOnAsync(l, state, done, cancellationToken)));

    private async Task AcceptOnAsync(TcpListener listener, string state, TaskCompletionSource<string> done, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var client = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
            _ = Task.Run(() => AnswerAsync(client, state, done, cancellationToken), CancellationToken.None);
        }
    }

    private async Task AnswerAsync(TcpClient client, string state, TaskCompletionSource<string> done, CancellationToken cancellationToken)
    {
        using (client)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(ReadLimit);
            try
            {
                var stream = client.GetStream();
                var (target, host) = await ReadRequestAsync(stream, limit.Token).ConfigureAwait(false);
                if (target is null || !target.StartsWith('/') || PathOf(target) != "/" || !OwnHost(host))
                {
                    await WriteAsync(stream, 404, string.Empty, limit.Token).ConfigureAwait(false);
                    return;
                }

                var query = _query.Read(target);
                if (_refusalWithoutState && !query.ContainsKey("code") && !query.ContainsKey("state"))
                {
                    // Plan 0.1.97: OpenRouter returns the state unchanged, but not when the user denies access (its PKCE docs). Such an answer
                    // (with or without an error) ends the wait as a refusal at once instead of a wrong state or a 404 and the 10-minute wait.
                    // It can only stop this sign-in: a code is never taken without this sign-in's state (below).
                    await WriteAsync(stream, 200, _pages.Failed, limit.Token).ConfigureAwait(false);
                    var reason = query.TryGetValue("error", out var refusal) ? " (" + Clean(refusal) + ")" : string.Empty;
                    done.TrySetException(new LoopbackSignInException("The sign-in was refused or not finished in the browser" + reason + ".") { Code = "denied" });
                    return;
                }

                if (!query.TryGetValue("code", out var code) && !query.ContainsKey("state") && !query.ContainsKey("error"))
                {
                    // Not an answer of the sign-in (the address opened by hand): nothing to do with it.
                    await WriteAsync(stream, 404, string.Empty, limit.Token).ConfigureAwait(false);
                    return;
                }

                if (!Pkce.SameState(state, query.GetValueOrDefault("state")))
                {
                    await WriteAsync(stream, 400, _pages.Failed, limit.Token).ConfigureAwait(false);
                    done.TrySetException(new LoopbackSignInException("The answer to the local address was not of this sign-in.") { Code = "state" });
                    return;
                }

                // A refusal is believed only with this sign-in's state (Google sends it back with the error too): another page cannot
                // pass a refusal off as the user's.
                if (query.TryGetValue("error", out var error))
                {
                    await WriteAsync(stream, 200, _pages.Failed, limit.Token).ConfigureAwait(false);
                    done.TrySetException(new LoopbackSignInException("The sign-in was refused in the browser (" + Clean(error) + ").") { Code = "denied" });
                    return;
                }

                if (string.IsNullOrEmpty(code))
                {
                    await WriteAsync(stream, 400, _pages.Failed, limit.Token).ConfigureAwait(false);
                    done.TrySetException(new LoopbackSignInException("No code came back from the sign-in.") { Code = "code" });
                    return;
                }

                await WriteAsync(stream, 200, _pages.Done, limit.Token).ConfigureAwait(false);
                done.TrySetResult(code);
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
            {
                // One connection that broke or said nothing; the listener waits for the next.
            }
        }
    }

    /// <summary>
    /// The request target of a GET request line and the Host header's value (null each when it is not there or the request is too long).
    /// </summary>
    private static async Task<(string? Target, string? Host)> ReadRequestAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaxRequestBytes];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            length += read;
            if (Encoding.ASCII.GetString(buffer, 0, length).Contains("\r\n\r\n", StringComparison.Ordinal))
            {
                break;
            }
        }

        var lines = Encoding.ASCII.GetString(buffer, 0, length).Split("\r\n");
        var parts = lines[0].Split(' ');
        var target = parts.Length == 3 && parts[0] == "GET" && parts[2].StartsWith("HTTP/", StringComparison.Ordinal) ? parts[1] : null;
        var host = lines.Skip(1).TakeWhile(l => l.Length > 0).Select(l => l.Split(':', 2)).Where(h => h.Length == 2
            && h[0].Trim().Equals("Host", StringComparison.OrdinalIgnoreCase)).Select(h => h[1].Trim()).FirstOrDefault();
        return (target, host);
    }

    /// <summary>Whether the Host header names this listener: the loopback IP or name with its port (any other name is not a sign-in's answer).</summary>
    private bool OwnHost(string? host)
    {
        var port = ":" + Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return host is not null && (host.Equals("127.0.0.1" + port, StringComparison.Ordinal)
            || host.Equals("localhost" + port, StringComparison.OrdinalIgnoreCase) || host.Equals("[::1]" + port, StringComparison.Ordinal));
    }

    private static string PathOf(string target)
    {
        var mark = target.IndexOf('?', StringComparison.Ordinal);
        return mark >= 0 ? target[..mark] : target;
    }

    private static string Clean(string error) => new([.. error.Where(c => char.IsAsciiLetterOrDigit(c) || c == '_').Take(40)]);

    private static async Task WriteAsync(NetworkStream stream, int status, string page, CancellationToken cancellationToken)
    {
        var reason = status switch { 200 => "OK", 400 => "Bad Request", _ => "Not Found" };
        var body = Encoding.UTF8.GetBytes(page);
        var head = Encoding.ASCII.GetBytes("HTTP/1.1 " + status.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + reason
            + "\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: " + body.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
        await stream.WriteAsync(head, cancellationToken).ConfigureAwait(false);
        await stream.WriteAsync(body, cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }
}
