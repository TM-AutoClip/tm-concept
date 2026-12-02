namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentChunk"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentChunk
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>The document.</summary>
    Guid DocumentId { get; }

    /// <summary>The document's profile (searches read one profile's passages).</summary>
    Guid ProfileId { get; }

    /// <summary>Its place in the document (0, 1, …).</summary>
    int Ordinal { get; }

    /// <summary>The page it starts on (PDF), or 0.</summary>
    int Page { get; }

    /// <summary>The heading it is under ("Chapter 2 › Trade"), or empty.</summary>
    string Heading { get; }

    /// <summary>The text.</summary>
    string Text { get; }
}
