namespace TMConcept.Providers.Common;

/// <summary>Header names <see cref="ProviderHttp"/> reads (1 Dec 2026, plan G2/G3).</summary>
public static class ProviderHeaders
{
    /// <summary>
    /// The request id headers of a provider that names none of its own: Anthropic's <c>request-id</c>, OpenAI's and most gateways'
    /// <c>x-request-id</c>, fal's <c>x-fal-request-id</c> (the list until 1 Dec 2026, then the default of <see cref="ProviderBase.RequestIdHeaders"/>).
    /// </summary>
    public static readonly IReadOnlyList<string> RequestIdDefaults = ["request-id", "x-request-id", "x-fal-request-id"];

    /// <summary>
    /// The beginnings of the headers a failed answer's log line carries (all about waiting and limits, never a key or a cookie): Retry-After,
    /// the x-ratelimit-* of OpenAI and most OpenAI-compatible APIs, the standard ratelimit-* and Anthropic's anthropic-ratelimit-*.
    /// </summary>
    public static readonly IReadOnlyList<string> LimitPrefixes = ["retry-after", "x-ratelimit-", "ratelimit", "anthropic-ratelimit-"];

    /// <summary>The longest value of one such header written (a long one is cut).</summary>
    public const int LimitValueMax = 80;

    /// <summary>The most such headers written on one line.</summary>
    public const int LimitCountMax = 12;
}
