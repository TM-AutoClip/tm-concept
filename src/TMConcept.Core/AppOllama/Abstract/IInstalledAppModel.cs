namespace TMConcept.Core.AppOllama;

/// <summary>The read side of <see cref="InstalledAppModel"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IInstalledAppModel
{
    /// <summary>The full tag (<c>qwen3.5:4b-q4_K_M</c>).</summary>
    string Tag { get; }

    /// <summary>Bytes of its layers and config (a layer shared with another model counts for both).</summary>
    long Bytes { get; }

    /// <summary>The blobs it uses (<c>sha256:…</c>, the config included).</summary>
    IReadOnlyList<string> Digests { get; }

    /// <summary>Whether every blob is on disk with its size (a blob removed by hand makes the model unusable).</summary>
    bool Complete { get; }
}
