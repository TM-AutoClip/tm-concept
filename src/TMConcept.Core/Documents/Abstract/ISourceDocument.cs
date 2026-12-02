namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="SourceDocument"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISourceDocument
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>The profile (channel) it was added in.</summary>
    Guid ProfileId { get; }

    /// <summary>What it was made from.</summary>
    DocumentKind Kind { get; }

    /// <summary>Title (the file name, the page's or the article's title).</summary>
    string Title { get; }

    /// <summary>The added file's own name (empty for a web page or an article).</summary>
    string OriginalName { get; }

    /// <summary>The app's copy, relative to the documents folder ("&lt;profile&gt;/&lt;sha256&gt;.pdf").</summary>
    string StoredFile { get; }

    /// <summary>The address of a web page or article (empty for a file).</summary>
    string Url { get; }

    /// <summary>The language code of a Wikipedia article ("tr", "en", …; empty otherwise).</summary>
    string Language { get; }

    /// <summary>SHA-256 of the copy (the same content is not added twice to a profile).</summary>
    string Sha256 { get; }

    /// <summary>
    /// SHA-256 of the whole added file (0.1.25; the same as <see cref="Sha256"/> unless it is a page range; empty for a web page, an article
    /// or a document added before): the read pages of the file are kept under it (<see cref="DocumentPageText"/>).
    /// </summary>
    string FileSha256 { get; }

    /// <summary>The first page of the file it holds (0.1.25; 1 for a whole PDF, the range's start for a page range, 0 otherwise or before).</summary>
    int FirstPage { get; }

    /// <summary>Bytes of the copy.</summary>
    long Bytes { get; }

    /// <summary>Pages (PDF), or 0.</summary>
    int Pages { get; }

    /// <summary>Pages without a text layer (PDF), or 0.</summary>
    int PagesWithoutText { get; }

    /// <summary>Characters of text kept.</summary>
    int Characters { get; }

    /// <summary>Passages.</summary>
    int Chunks { get; }

    /// <summary>Whether it can be used.</summary>
    DocumentStatus Status { get; }

    /// <summary>A short code for the user's note ("cut": the text was cut at the limit; "no_text": nothing could be read).</summary>
    string StatusDetail { get; }

    /// <summary>The cutting rules' version it was cut with (<see cref="DocumentLimits.ChunkerVersion"/>).</summary>
    int ChunkerVersion { get; }

    /// <summary>Added (UTC).</summary>
    DateTimeOffset AddedAtUtc { get; }
}
