namespace TMConcept.Providers.Common;

/// <summary>
/// Reads the human part of a provider's error body for the log line and the message (1 Dec 2026, plan "gelistirici-todo-concept-plani" G5):
/// each provider's shape is its own (OpenRouter puts the upstream provider's real message under <c>error.metadata</c>), so the provider
/// gives its reader (<see cref="ProviderBase.Errors"/>) instead of one parser guessing for all.
/// </summary>
public interface IProviderErrorReader
{
    /// <summary>The detail of <paramref name="body"/> (not yet masked or shortened; <see cref="ProviderHttp"/> does both).</summary>
    string Detail(string body);

    /// <summary>
    /// The failure code this provider's body names on its own (plan 0.1.98: the Gemini API answers a wrong key with 400 <c>API_KEY_INVALID</c>,
    /// not 401); null: the code follows from the HTTP status as for every provider.
    /// </summary>
    string? Code(int status, string body);
}
