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
}
