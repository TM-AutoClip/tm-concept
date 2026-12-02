using System.Globalization;

namespace TMConcept.Core.Documents;

/// <summary>The contract of <see cref="PassageRetriever"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface IPassageRetriever
{
    /// <summary>
    /// The grounding of one call: passages of <paramref name="search"/> within its budget, counted with <paramref name="tokens"/>;
    /// <paramref name="documents"/> gives the titles (documents not in it are left out).
    /// </summary>
    DocumentGrounding Select(DocumentSearch search, IReadOnlyList<SourceDocument> documents, Func<string, long> tokens);

    /// <summary>The passages of every ranking fused by reciprocal rank, best first (empty when no ranking found anything).</summary>
    IReadOnlyList<DocumentChunk> Fused(DocumentSearch search);
}
