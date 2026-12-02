namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentDigest"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentDigest
{
    /// <summary>See <see cref="DocumentDigest.Notes"/>.</summary>
    IReadOnlyList<DocumentChunk> Notes { get; }

    /// <summary>See <see cref="DocumentDigest.Calls"/>.</summary>
    int Calls { get; }

    /// <summary>See <see cref="DocumentDigest.CostUsd"/>.</summary>
    decimal CostUsd { get; }
}
