namespace TMConcept.Providers.Common;

/// <summary>
/// Who a request goes to, for <see cref="ProviderHttp"/>'s log lines and errors (1 Dec 2026, plan "gelistirici-todo-concept-plani"
/// G2/G4/G5): the provider's name, the model (empty: none, e.g. a key test), the response headers that carry the provider's request id (the
/// first present one wins) and the provider's error body reader. A provider makes its own with <see cref="ProviderBase.Call"/>.
/// </summary>
public sealed record ProviderCall(string Provider, string Model, IReadOnlyList<string> RequestIdHeaders, IProviderErrorReader Errors);
