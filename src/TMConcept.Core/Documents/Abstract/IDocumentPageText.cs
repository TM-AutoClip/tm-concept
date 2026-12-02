namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentPageText"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentPageText
{
    /// <summary>The profile.</summary>
    Guid ProfileId { get; }

    /// <summary>SHA-256 of the whole PDF file.</summary>
    string FileSha256 { get; }

    /// <summary>The page number in the file (1, 2, …).</summary>
    int Page { get; }

    /// <summary>The page's text as read (not cleaned yet; empty = no text on it).</summary>
    string Text { get; }

    /// <summary>What produced it (<see cref="PageTextSources"/>: the text layer, <c>ocr:…</c> or <c>vision:provider/model</c>).</summary>
    string Source { get; }

    /// <summary>When it was read (UTC).</summary>
    DateTimeOffset ReadAtUtc { get; }
}
