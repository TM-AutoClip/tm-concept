using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;

namespace TMConcept.Providers.OAuth;

/// <summary>
/// The shared flow of a sign-in that ends in an API key (plan 0.1.97): PKCE S256 and a state of its own, a one-time listener on the loopback
/// address, the address shown and the browser opened, a wait of <see cref="BrowserWait"/> that the page's Cancel ends, a code from the local
/// address or pasted by the user (<see cref="Paste"/>), the exchange, and the key saved as the connection's row. Only one sign-in waits at a
/// time. A provider class says only its own parts: the address the browser opens (<see cref="AuthorizationAddress"/>) and the exchange
/// (<see cref="ExchangeAsync"/>). Nothing secret is logged: the log says what happened, never a code, a verifier or a key.
/// </summary>
public abstract class KeySignInBase(IApiKeyStore keys, ILoopbackListenerFactory listeners, IRedirectQuery redirects, TimeProvider clock, ILogger logger)
    : IKeySignIn
{
    /// <summary>The longest wait for the browser (the provider's code is valid that long too).</summary>
    public static readonly TimeSpan BrowserWait = TimeSpan.FromMinutes(10);

    private readonly Lock _lock = new();

    // The waiting sign-in: its state and the paste box's code (both null when none waits).
    private string? _state;
    private TaskCompletionSource<string>? _pasted;

    /// <inheritdoc />
    public abstract string Provider { get; }

    /// <inheritdoc />
    public abstract string Name { get; }

    /// <inheritdoc />
    public abstract Guid ConnectionKeyId { get; }

    /// <inheritdoc />
    public abstract Uri RevokePage { get; }

    /// <inheritdoc />
    public bool Waiting
    {
        get
        {
            lock (_lock)
            {
                return _state is not null;
            }
        }
    }

    /// <inheritdoc />
    public Task<ApiKey?> ConnectionAsync(CancellationToken cancellationToken) => keys.GetAsync(ConnectionKeyId, cancellationToken);

    /// <inheritdoc />
    public async Task<ApiKey> SignInAsync(string label, LoopbackPages pages, IKeySignInBrowser browser, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(browser);
        var verifier = Pkce.NewVerifier();
        var state = Pkce.NewState();
        var pasted = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_lock)
        {
            if (_state is not null)
            {
                throw new KeySignInException("Another sign-in is waiting for the browser.") { Code = "busy" };
            }

            _state = state;
            _pasted = pasted;
        }

        try
        {
            string code;
            using (var listener = listeners.Start(pages, RefusalWithoutState))
            {
                var address = AuthorizationAddress(listener.LocalhostRedirectUri, Pkce.Challenge(verifier), state);
                logger.LogInformation("{Provider} sign-in: listening on the loopback address for the browser's answer", Name);
                browser.Show(address);
                if (!browser.Open(address))
                {
                    logger.LogWarning("{Provider} sign-in: the browser could not be opened; the address is shown to copy", Name);
                }

                code = await WaitAsync(listener, state, pasted, cancellationToken).ConfigureAwait(false);
            }

            var secret = (await ExchangeAsync(code, verifier, cancellationToken).ConfigureAwait(false)).Trim();
            if (secret.Length == 0)
            {
                throw new KeySignInException(Name + " gave no key for the code.") { Code = "no_key" };
            }

            var now = clock.GetUtcNow();
            var key = new ApiKey
            {
                Id = ConnectionKeyId,
                Provider = Provider,
                Label = label.Trim(),
                Secret = secret,
                CreatedAtUtc = now,

                // The provider made the key for this account a moment ago: it counts as tested (the key chosen for a list or a step is the
                // last one that passed its test).
                LastOkAtUtc = now,
            };
            await keys.SaveAsync(key, cancellationToken).ConfigureAwait(false);
            logger.LogInformation("{Provider} sign-in completed; the key is saved as its connection row", Name);
            return key;
        }
        finally
        {
            lock (_lock)
            {
                _state = null;
                _pasted = null;
            }
        }
    }

    /// <inheritdoc />
    public bool Paste(string text)
    {
        var value = (text ?? string.Empty).Trim();
        string? state;
        TaskCompletionSource<string>? pasted;
        lock (_lock)
        {
            state = _state;
            pasted = _pasted;
        }

        if (state is null || pasted is null || value.Length == 0 || value.Any(char.IsWhiteSpace))
        {
            return false;
        }

        if (value.Contains('?', StringComparison.Ordinal))
        {
            // The whole address the browser ended on: its code is taken only with this sign-in's state.
            var query = redirects.Read(value);
            if (!query.TryGetValue("code", out var code) || code.Length == 0 || !Pkce.SameState(state, query.GetValueOrDefault("state")))
            {
                logger.LogWarning("{Provider} sign-in: a pasted address had no code or not this sign-in's state; it was not used", Name);
                return false;
            }

            value = code;
        }

        logger.LogInformation("{Provider} sign-in: a pasted code is used", Name);
        return pasted.TrySetResult(value);
    }

    /// <inheritdoc />
    public async Task<bool> DisconnectAsync(CancellationToken cancellationToken)
    {
        if (await keys.GetAsync(ConnectionKeyId, cancellationToken).ConfigureAwait(false) is null)
        {
            return false;
        }

        await keys.DeleteAsync(ConnectionKeyId, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("{Provider} connection: its key row was deleted on this computer (revoking it is done on the provider's page)", Name);
        return true;
    }

    /// <summary>
    /// Whether the provider sends no state back when the user refuses (OpenRouter): such an answer then ends the wait as a refusal at once.
    /// </summary>
    protected virtual bool RefusalWithoutState => false;

    /// <summary>The address the browser opens: the provider's sign-in page with the redirect address, the S256 challenge and the state.</summary>
    protected abstract Uri AuthorizationAddress(Uri redirectUri, string challenge, string state);

    /// <summary>Exchanges the code (with the PKCE verifier) for the account's new key.</summary>
    protected abstract Task<string> ExchangeAsync(string code, string verifier, CancellationToken cancellationToken);

    /// <summary>The code from the local address or the paste box, whichever comes first, within <see cref="BrowserWait"/>.</summary>
    private async Task<string> WaitAsync(ILoopbackCodeListener listener, string state, TaskCompletionSource<string> pasted,
        CancellationToken cancellationToken)
    {
        using var wait = new CancellationTokenSource(BrowserWait, clock);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, wait.Token);
        await using var stopPaste = linked.Token.Register(() => pasted.TrySetCanceled(linked.Token)).ConfigureAwait(false);
        var fromBrowser = listener.WaitForCodeAsync(state, linked.Token);
        try
        {
            var first = await Task.WhenAny(fromBrowser, pasted.Task).ConfigureAwait(false);
            return await first.ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("{Provider} sign-in: no answer from the browser in {Minutes} minutes", Name, BrowserWait.TotalMinutes);
            throw new KeySignInException("The browser did not come back in time.", ex) { Code = "timeout" };
        }
        catch (LoopbackSignInException ex)
        {
            logger.LogWarning("{Provider} sign-in: the browser's answer ended it ({Code})", Name, ex.Code);
            throw new KeySignInException(ex.Message, ex) { Code = ex.Code };
        }
        finally
        {
            // The listener's wait ends too when the code came from the paste box (it closes itself when its wait ends).
            await linked.CancelAsync().ConfigureAwait(false);
            listener.Dispose();
            try
            {
                await fromBrowser.ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException or LoopbackSignInException or System.Net.Sockets.SocketException
                or ObjectDisposedException)
            {
                // Its end after the other way won, or the reason already thrown above.
            }
        }
    }
}
