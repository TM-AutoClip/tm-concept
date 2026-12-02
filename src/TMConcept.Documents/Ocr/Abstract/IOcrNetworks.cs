namespace TMConcept.Documents.Ocr;

/// <summary>The two networks of the OCR: the line detector and the line recogniser.</summary>
public interface IOcrNetworks
{
    /// <summary>Finds the text lines.</summary>
    IOcrNetwork Detector { get; }

    /// <summary>Reads one line.</summary>
    IOcrNetwork Recognizer { get; }
}
