namespace TMConcept.Documents.Pdf;

/// <summary>The size in pixels of a page image (a rendered PDF page, a decoded scan).</summary>
public interface IPageImageSize
{
    /// <summary>Width in pixels.</summary>
    int Width { get; }

    /// <summary>Height in pixels.</summary>
    int Height { get; }
}
