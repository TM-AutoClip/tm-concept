namespace TMConcept.Core.AppOllama;

/// <summary>The contract of <see cref="AppModelSet"/>: every model the app offers for its own Ollama copy (built in, then added by the repository's catalog).</summary>
public interface IAppModelSet
{
    /// <summary>The built-in models, then the added ones.</summary>
    IReadOnlyList<AppModelInfo> Models { get; }

    /// <summary>Adds the models whose tag is new, each with the SHA-256 digest of its manifest; returns how many were added.</summary>
    int Add(IEnumerable<AppModelInfo> models, IReadOnlyDictionary<string, string> digests);

    /// <summary>The manifest digest an added model must have after its pull (<c>sha256:…</c>); null for a built-in or unknown tag.</summary>
    string? ManifestDigest(string tag);
}
