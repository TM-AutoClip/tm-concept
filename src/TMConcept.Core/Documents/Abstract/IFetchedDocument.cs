namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="FetchedDocument"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IFetchedDocument
{
    /// <summary>See <see cref="FetchedDocument.Kind"/>.</summary>
    DocumentKind Kind { get; }

    /// <summary>See <see cref="FetchedDocument.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="FetchedDocument.Url"/>.</summary>
    string Url { get; }

    /// <summary>See <see cref="FetchedDocument.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="FetchedDocument.Content"/>.</summary>
    byte[] Content { get; }

    /// <summary>See <see cref="FetchedDocument.Extension"/>.</summary>
    string Extension { get; }
}
