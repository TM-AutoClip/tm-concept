using TMConcept.Core.Chat;

namespace TMConcept.Providers.Common;

/// <summary>
/// Who a request goes to, for <see cref="ProviderHttp"/>'s log lines and errors (1 Dec 2026, plan "gelistirici-todo-concept-plani"
/// G2/G4/G5): the provider's name, the model (empty: none, e.g. a key test), the response headers that carry the provider's request id (the
/// first present one wins) and the provider's error body reader. A provider makes its own with <see cref="ProviderBase.Call"/>.
/// </summary>
public sealed record ProviderCall(string Provider, string Model, IReadOnlyList<string> RequestIdHeaders, IProviderErrorReader Errors) : IProviderCall
{
    /// <summary>
    /// The images the request carries (0.1.77): when there are any, a failed request's log line says "N images, X KB" in place of its body,
    /// so no picture (base64) ever reaches the log.
    /// </summary>
    public int ImageCount { get; init; }

    /// <summary>The size of <see cref="ImageCount"/> images all together.</summary>
    public long ImageBytes { get; init; }

    /// <summary>The same call for a request that carries <paramref name="images"/> (none: unchanged).</summary>
    public ProviderCall WithImages(IReadOnlyList<ImagePart>? images) =>
        images is { Count: > 0 } ? this with { ImageCount = images.Count, ImageBytes = images.Sum(i => (long)i.Data.Length) } : this;
}
