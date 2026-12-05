using TMConcept.Core.Keys;

namespace TMConcept.Providers.OAuth;

/// <summary>
/// A sign-in that ends in an API key of the user's own account (plan 0.1.97: "Connect with OpenRouter", OAuth PKCE): the browser asks the
/// user, the code that comes back is exchanged for a key, and the key is kept as one row of the key store (<see cref="ConnectionKeyId"/>), so
/// every step uses it like a pasted key. The pasted API key stays the other way in. Never logs a code, a verifier or a key.
/// </summary>
public interface IKeySignIn
{
    /// <summary>The provider code the key is for.</summary>
    string Provider { get; }

    /// <summary>The provider's name as the page shows it.</summary>
    string Name { get; }

    /// <summary>The id of the key row the sign-in writes (one per provider: connecting again replaces it).</summary>
    Guid ConnectionKeyId { get; }

    /// <summary>The provider's page where the user revokes the key (the app only deletes its copy).</summary>
    Uri RevokePage { get; }

    /// <summary>Whether a sign-in waits for the browser now.</summary>
    bool Waiting { get; }

    /// <summary>The key row of the connection; null when not connected.</summary>
    Task<ApiKey?> ConnectionAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Connects: shows and opens the sign-in address through <paramref name="browser"/>, waits up to ten minutes for the code (from the local
    /// address, or pasted with <see cref="Paste"/>), exchanges it for a key and saves it as the row <paramref name="label"/>. Ends with a
    /// <see cref="KeySignInException"/> (why), a <see cref="Core.Providers.ProviderException"/> (the exchange failed) or the cancellation.
    /// </summary>
    Task<ApiKey> SignInAsync(string label, LoopbackPages pages, IKeySignInBrowser browser, CancellationToken cancellationToken);

    /// <summary>
    /// Hands the running sign-in a code the user pasted: the code alone, or the whole address the browser ended on (its state must be this
    /// sign-in's). False when no sign-in waits or nothing could be read from the text.
    /// </summary>
    bool Paste(string text);

    /// <summary>Deletes the connection's key row for good (the user's choice); false when there was none.</summary>
    Task<bool> DisconnectAsync(CancellationToken cancellationToken);
}
