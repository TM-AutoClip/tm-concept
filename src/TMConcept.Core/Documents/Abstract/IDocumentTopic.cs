namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentTopic"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentTopic
{
    /// <summary>See <see cref="DocumentTopic.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="DocumentTopic.Documents"/>.</summary>
    IReadOnlyList<string> Documents { get; }

    /// <summary>The documents that cover it (empty = not known: every chosen document is searched).</summary>
    IReadOnlyList<Guid> DocumentIds { get; }

    /// <summary>Search words in the documents' language (empty = none).</summary>
    IReadOnlyList<string> Keywords { get; }
}
