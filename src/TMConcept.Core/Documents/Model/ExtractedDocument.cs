namespace TMConcept.Core.Documents;

/// <summary>
/// The text read from a document: its title (empty = the file name), its pieces in order, its pages (of a page range: the pages read) and
/// the pages left without text.
/// </summary>
public sealed record ExtractedDocument(string Title, IReadOnlyList<ExtractedSection> Sections, int Pages = 0, int PagesWithoutText = 0) : IExtractedDocument
{
    /// <summary>Pages without a text layer whose text a text-extraction model read (0.1.24).</summary>
    public int PagesRecognized { get; init; }

    /// <summary>Pages without a text layer whose text extraction failed (logged; 0.1.24).</summary>
    public int PagesUnread { get; init; }

    /// <summary>Why the text extraction of scanned pages stopped before the end: the provider's error code or <c>error</c> (empty = it did not; 0.1.24).</summary>
    public string RecognitionStopped { get; init; } = string.Empty;

    /// <summary>Pages taken as kept from an earlier read instead of being read again (0.1.25).</summary>
    public int PagesReused { get; init; }

    /// <summary>Pages without a text layer whose images are all in a format that cannot be read (JPEG 2000, JBIG2, CCITT fax; 0.1.25).</summary>
    public int PagesUnsupported { get; init; }

    /// <summary>Whether reading stopped at <see cref="DocumentLimits.CharactersMax"/> before the last page (0.1.24: the rest is not even read).</summary>
    public bool StoppedAtLimit { get; init; }

    /// <summary>Characters of text.</summary>
    public int Characters => Sections.Sum(s => s.Text.Length);
}
