namespace TMConcept.Speech.Embeddings;

/// <summary>The local embedding model loaded in the speech worker.</summary>
internal interface IOnnxEmbedder : IDisposable
{
    /// <summary>The library version, for the log.</summary>
    string RuntimeVersion { get; }

    /// <summary>The vectors of <paramref name="texts"/>.</summary>
    List<float[]> Embed(IReadOnlyList<string> texts);
}
