namespace TMConcept.Providers.Common;

/// <summary>What a provider request is, for its log lines and error reading: provider, model, the request-id headers and the error reader.</summary>
public interface IProviderCall
{
    /// <summary>The provider's name.</summary>
    string Provider { get; }

    /// <summary>The model id (empty when the call has none).</summary>
    string Model { get; }

    /// <summary>The headers that carry the provider's request id, in order.</summary>
    IReadOnlyList<string> RequestIdHeaders { get; }

    /// <summary>Reads the provider's error answers.</summary>
    IProviderErrorReader Errors { get; }

    /// <summary>The failure code of a 429 answer (<c>rate</c>; a provider with a fixed limit of its own names it, e.g. <c>rate.nvidia</c>).</summary>
    string RateCode { get; }

    /// <summary>How many images the request carries (counted for its log line, never written).</summary>
    int ImageCount { get; }

    /// <summary>How many bytes of images the request carries.</summary>
    long ImageBytes { get; }

    /// <summary>Neither the request body nor the answer is ever written to a log line (a sign-in's key exchange, plan 0.1.97).</summary>
    bool SensitiveBody { get; }
}
