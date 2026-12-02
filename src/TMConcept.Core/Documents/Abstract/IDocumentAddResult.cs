namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="DocumentAddResult"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IDocumentAddResult
{
    /// <summary>See <see cref="DocumentAddResult.Document"/>.</summary>
    SourceDocument Document { get; }

    /// <summary>See <see cref="DocumentAddResult.EmbeddingError"/>.</summary>
    string EmbeddingError { get; }

    /// <summary>The profile had this content already and <see cref="Document"/> is that one (only when the caller asked to reuse it).</summary>
    bool Existed { get; }

    /// <summary>Scanned pages whose text a text-extraction model read (0.1.24).</summary>
    int PagesRecognized { get; }

    /// <summary>Scanned pages whose text extraction failed or had no image to send (0.1.24; the reasons are in the log).</summary>
    int PagesUnread { get; }

    /// <summary>Pages taken as kept from an earlier read of the same file instead of being read again (0.1.25).</summary>
    int PagesReused { get; }

    /// <summary>Scanned pages whose images are in a format that cannot be read (JPEG 2000, JBIG2, CCITT fax; 0.1.25).</summary>
    int PagesUnsupported { get; }

    /// <summary>Why the text extraction of scanned pages stopped before the end: the provider's error code or <c>error</c> (empty = it did not; the pages read before are kept).</summary>
    string RecognitionStopped { get; }
}
