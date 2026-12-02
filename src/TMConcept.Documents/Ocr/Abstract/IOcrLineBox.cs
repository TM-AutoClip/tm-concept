namespace TMConcept.Documents.Ocr;

/// <summary>A text line found on a page image: its box in pixels.</summary>
public interface IOcrLineBox
{
    /// <summary>Left edge.</summary>
    int X { get; }

    /// <summary>Top edge.</summary>
    int Y { get; }

    /// <summary>Width.</summary>
    int Width { get; }

    /// <summary>Height.</summary>
    int Height { get; }
}
