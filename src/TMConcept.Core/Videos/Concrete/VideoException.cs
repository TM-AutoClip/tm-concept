using TMConcept.Core.Diagnostics;

namespace TMConcept.Core.Videos;

/// <summary>
/// A video could not be made (<see cref="Code"/>: "scenes", "speech", "images", "code", "render", "mux", "music" (0.1.44: the background
/// music file is missing, damaged or silent, checked before anything is paid for), "files", "missing", or <see cref="ProviderPrefix"/> + the
/// provider's failure code).
/// </summary>
public sealed class VideoException : ConceptException
{
    /// <summary>Start of <see cref="Code"/> when a provider call failed ("provider:truncated").</summary>
    public const string ProviderPrefix = "provider:";

    /// <summary>Creates.</summary>
    public VideoException()
    {
    }

    /// <summary>Creates.</summary>
    public VideoException(string message)
        : base(message)
    {
    }

    /// <summary>Creates.</summary>
    public VideoException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Failure code.</summary>
    public string Code { get; init; } = "render";

    /// <summary>The cost spent before the failure.</summary>
    public decimal SpentUsd { get; init; }

    /// <summary>The warnings gathered before the failure (<see cref="VideoWarnings"/> codes): they are shown with the failure.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
