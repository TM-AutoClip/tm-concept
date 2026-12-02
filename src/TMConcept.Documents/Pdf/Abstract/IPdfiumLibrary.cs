namespace TMConcept.Documents.Pdf;

/// <summary>The loaded PDFium library: opens a document, counts and renders its pages, closes it.</summary>
internal interface IPdfiumLibrary
{
    /// <summary>Opens a PDF file; its handle.</summary>
    IntPtr OpenDocument(string file);

    /// <summary>The number of pages of an open document.</summary>
    int PageCount(IntPtr document);

    /// <summary>Closes an open document.</summary>
    void CloseDocument(IntPtr document);

    /// <summary>Renders one page within the pixel limits.</summary>
    RenderedPage Render(IntPtr document, int index, int dpi, long pixelsMax, int sideMax);
}
