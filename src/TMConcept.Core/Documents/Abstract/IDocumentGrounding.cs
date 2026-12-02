namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentGrounding"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentGrounding
{
    /// <summary>See <see cref="DocumentGrounding.Documents"/>.</summary>
    IReadOnlyList<GroundingDocument> Documents { get; }

    /// <summary>See <see cref="DocumentGrounding.Passages"/>.</summary>
    IReadOnlyList<GroundingPassage> Passages { get; }

    /// <summary>Whether a search found the passages (false: no query, or nothing matched it, so they were spread over the documents).</summary>
    bool Matched { get; }
}
