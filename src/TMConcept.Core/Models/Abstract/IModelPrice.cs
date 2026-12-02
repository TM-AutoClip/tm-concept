namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="ModelPrice"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IModelPrice
{
    /// <summary>Provider code.</summary>
    string Provider { get; }

    /// <summary>Model id.</summary>
    string Id { get; }

    /// <summary>Input price.</summary>
    decimal? InputUsd { get; }

    /// <summary>Output price.</summary>
    decimal? OutputUsd { get; }

    /// <summary>Cache read price.</summary>
    decimal? CacheReadUsd { get; }

    /// <summary>Cache write price.</summary>
    decimal? CacheWriteUsd { get; }

    /// <summary>Long-context input price.</summary>
    decimal? LongInputUsd { get; }

    /// <summary>Long-context output price.</summary>
    decimal? LongOutputUsd { get; }

    /// <summary>Price of one image.</summary>
    decimal? ImageUsd { get; }

    /// <summary>Price per one million characters of speech.</summary>
    decimal? SpeechUsdPerMillionCharacters { get; }

    /// <summary>Price of one generated piece of music (0.1.46).</summary>
    decimal? MusicUsdPerPiece { get; }

    /// <summary>Price of one minute of generated music (0.1.46).</summary>
    decimal? MusicUsdPerMinute { get; }
}
