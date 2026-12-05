using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;
using TMConcept.Core.Providers;
using TMConcept.Providers.Common;
using TMConcept.Providers.OpenAICompatible;

namespace TMConcept.Providers.OAuth;

/// <summary>
/// "Connect with OpenRouter" (plan 0.1.97, OpenRouter's OAuth PKCE): the browser opens <c>openrouter.ai/auth</c> with the local address as
/// <c>callback_url</c> (OpenRouter allows <c>localhost</c> on any port), the S256 challenge and the state; the code that comes back is
/// exchanged at <c>POST /api/v1/auth/keys</c> (<c>{"code", "code_verifier", "code_challenge_method"}</c> → <c>{"key"}</c>) for a key of the
/// user's own account. Neither body ever reaches a log (<see cref="ProviderCall.SensitiveBody"/>). The key is kept as the row
/// <see cref="KeyId"/> of the key store; "Disconnect" deletes it here and the user revokes it on <see cref="RevokePage"/>.
/// </summary>
public sealed class OpenRouterKeySignIn(IProviderHttp http, IApiKeyStore keys, ILoopbackListenerFactory listeners, IRedirectQuery redirects,
    TimeProvider clock, ILogger<OpenRouterKeySignIn> logger) : KeySignInBase(keys, listeners, redirects, clock, logger)
{
    /// <summary>The fixed id of the connection's key row (one per provider; connecting again replaces it).</summary>
    public static readonly Guid KeyId = new("6f70656e-726f-7574-6572-636f6e6e6563");

    /// <summary>OpenRouter's sign-in page.</summary>
    public static readonly Uri AuthPage = new("https://openrouter.ai/auth");

    /// <summary>OpenRouter's key exchange.</summary>
    public static readonly Uri ExchangeAddress = new("https://openrouter.ai/api/v1/auth/keys");

    private static readonly IProviderErrorReader Errors = new OpenRouterErrorReader();

    /// <inheritdoc />
    public override string Provider => OpenRouterProvider.ProviderCode;

    /// <inheritdoc />
    public override string Name => "OpenRouter";

    /// <inheritdoc />
    public override Guid ConnectionKeyId => KeyId;

    /// <inheritdoc />
    public override Uri RevokePage { get; } = new("https://openrouter.ai/settings/keys");

    /// <inheritdoc />
    /// <remarks>OpenRouter's PKCE docs: the state comes back unchanged, but not when the user denies access.</remarks>
    protected override bool RefusalWithoutState => true;

    /// <inheritdoc />
    protected override Uri AuthorizationAddress(Uri redirectUri, string challenge, string state)
    {
        ArgumentNullException.ThrowIfNull(redirectUri);
        return new Uri(AuthPage + "?callback_url=" + Uri.EscapeDataString(redirectUri.OriginalString)
            + "&code_challenge=" + Uri.EscapeDataString(challenge) + "&code_challenge_method=S256&state=" + Uri.EscapeDataString(state));
    }

    /// <inheritdoc />
    protected override async Task<string> ExchangeAsync(string code, string verifier, CancellationToken cancellationToken)
    {
        var body = new JsonObject { ["code"] = code, ["code_verifier"] = verifier, ["code_challenge_method"] = "S256" }.ToJsonString();
        var call = new ProviderCall(Name, string.Empty, ProviderHeaders.RequestIdDefaults, Errors) { SensitiveBody = true };

        // No key yet: the code is the secret every log line and error text masks besides the patterns.
        var reply = await http.SendAsync(() => new HttpRequestMessage(HttpMethod.Post, ExchangeAddress)
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
        }, call, code, cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonNode.Parse(reply.Body)?["key"] is JsonValue key && key.TryGetValue<string>(out var text) ? text : string.Empty;
        }
        catch (JsonException ex)
        {
            throw new ProviderException(Name + " returned a key answer that could not be read.", ex) { Code = "http", RequestId = reply.RequestId };
        }
    }
}
