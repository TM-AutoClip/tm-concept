using TMConcept.Core.Models;

namespace TMConcept.Core.AppOllama;

/// <summary>The read side of <see cref="AppModelInfo"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IAppModelInfo
{
    /// <summary>The exact Ollama tag that is pulled (<c>qwen3.5:4b-q4_K_M</c>; never a floating one such as <c>latest</c>).</summary>
    string Tag { get; }

    /// <summary>Display name ("Qwen 3.5 4B").</summary>
    string Name { get; }

    /// <summary>The model family (<c>qwen3.5</c>, <c>gemma4</c>, <c>gpt-oss</c>).</summary>
    string Family { get; }

    /// <summary>Bytes of the download (every layer of the tag's manifest).</summary>
    long Bytes { get; }

    /// <summary>The context the app loads it with (<c>num_ctx</c>): what fits its card class next to the weights.</summary>
    long ContextTokens { get; }

    /// <summary>The longest context the model was trained with (an upper limit for <see cref="ContextTokens"/>).</summary>
    long TrainedContextTokens { get; }

    /// <summary>About how many bytes of graphics memory one token of context takes (the KV cache at f16; an estimate).</summary>
    long KvBytesPerToken { get; }

    /// <summary>It reads images.</summary>
    bool Vision { get; }

    /// <summary>It can think before it answers (Ollama's <c>think</c>; the app sends it off by default).</summary>
    bool CanThink { get; }

    /// <summary>The license code (<c>apache-2.0</c>), named in the picker by <c>license.{code}</c>.</summary>
    string License { get; }

    /// <summary>What the license allows.</summary>
    LicenseUse LicenseUse { get; }

    /// <summary>Where the license is.</summary>
    string LicenseUrl { get; }

    /// <summary>The Ollama library page the tag and its size were read from.</summary>
    string SourceUrl { get; }
}
