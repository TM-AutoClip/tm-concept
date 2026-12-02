using Microsoft.Extensions.Logging.Abstractions;
using TMConcept.Documents.Extractors;
using TMConcept.Tests.Fakes;

namespace TMConcept.Tests;

/// <summary>
/// The PDF reader of tests that only read text layers (0.1.78 review: the extractor has no parameterless constructor any more): its renderer
/// cannot draw (<see cref="FakePdfPageRenderer.Ready"/> false, as on a computer without the PDFium component), so PdfPig alone reads.
/// </summary>
internal static class TestPdfExtractor
{
    public static PdfExtractor TextOnly() =>
        new(new FakePdfPageRenderer { Ready = false }, new FakePageImageEncoder(), new TMConcept.Core.Documents.PageTextQuality(), NullLogger<PdfExtractor>.Instance);
}
