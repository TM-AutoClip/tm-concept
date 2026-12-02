namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="ExtractedDocument"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IExtractedDocument
{
    /// <summary>See <see cref="ExtractedDocument.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="ExtractedDocument.Sections"/>.</summary>
    IReadOnlyList<ExtractedSection> Sections { get; }

    /// <summary>See <see cref="ExtractedDocument.Pages"/>.</summary>
    int Pages { get; }

    /// <summary>See <see cref="ExtractedDocument.PagesWithoutText"/>.</summary>
    int PagesWithoutText { get; }

    /// <summary>Pages without a text layer whose text a text-extraction model read (0.1.24).</summary>
    int PagesRecognized { get; }

    /// <summary>Pages without a text layer whose text extraction failed (logged; 0.1.24).</summary>
    int PagesUnread { get; }

    /// <summary>Why the text extraction of scanned pages stopped before the end: the provider's error code or <c>error</c> (empty = it did not; 0.1.24).</summary>
    string RecognitionStopped { get; }

    /// <summary>Pages taken as kept from an earlier read instead of being read again (0.1.25).</summary>
    int PagesReused { get; }

    /// <summary>Pages without a text layer whose images are all in a format that cannot be read (JPEG 2000, JBIG2, CCITT fax; 0.1.25).</summary>
    int PagesUnsupported { get; }

    /// <summary>Whether reading stopped at <see cref="DocumentLimits.CharactersMax"/> before the last page (0.1.24: the rest is not even read).</summary>
    bool StoppedAtLimit { get; }

    /// <summary>Characters of text.</summary>
    int Characters { get; }
}
