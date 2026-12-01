using Shouldly;
using TMConcept.Documents.Extractors;
using TMConcept.Documents.Pdf;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// Draws a page as a white picture of 10 × 14 pixels; may refuse given pages, or the file. <see cref="Ready"/> false is a renderer that
/// cannot draw (the PDFium component not installed): the extractor reads with PdfPig only.
/// </summary>
internal sealed class FakePdfPageRenderer : IPdfPageRenderer
{
    public bool Ready { get; init; } = true;

    public int PageCount { get; init; } = 99;

    public bool FailOpen { get; init; }

    public int[] FailOn { get; init; } = [];

    public int Opened { get; private set; }

    public int OpenTries { get; private set; }

    public int Closed { get; private set; }

    public List<int> Drawn { get; } = [];

    public IPdfRenderDocument Open(string file)
    {
        OpenTries++;
        if (FailOpen)
        {
            throw new InvalidDataException("PDFium could not open the PDF (not a PDF, or damaged).");
        }

        Opened++;
        return new Document(this);
    }

    private sealed class Document(FakePdfPageRenderer owner) : IPdfRenderDocument
    {
        public int Pages => owner.PageCount;

        public RenderedPage Render(int page, int dpi, long pixelsMax)
        {
            dpi.ShouldBe(PdfExtractor.RenderDpi);
            pixelsMax.ShouldBe(PdfExtractor.RenderPixelsMax);
            if (owner.FailOn.Contains(page))
            {
                throw new InvalidDataException("PDFium could not load page " + page + ".");
            }

            owner.Drawn.Add(page);
            var pixels = new byte[10 * 14 * 4];
            Array.Fill(pixels, (byte)255);
            return new RenderedPage(10, 14, pixels);
        }

        public void Dispose() => owner.Closed++;
    }
}
