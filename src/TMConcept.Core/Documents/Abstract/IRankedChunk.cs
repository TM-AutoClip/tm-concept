namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="RankedChunk"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IRankedChunk
{
    /// <summary>See <see cref="RankedChunk.Chunk"/>.</summary>
    DocumentChunk Chunk { get; }

    /// <summary>See <see cref="RankedChunk.Score"/>.</summary>
    double Score { get; }
}
