namespace TMConcept.Core.Duplicates;

/// <summary>The read side of <see cref="EmbeddingResult"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IEmbeddingResult
{
    /// <summary>See <see cref="EmbeddingResult.Vectors"/>.</summary>
    IReadOnlyList<float[]> Vectors { get; }

    /// <summary>See <see cref="EmbeddingResult.Tokens"/>.</summary>
    long Tokens { get; }
}
