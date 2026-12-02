using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Documents;

/// <inheritdoc cref="IDocumentLibraryText" />
public sealed class DocumentLibraryText(IDocumentTextReader reader, global::TMConcept.Documents.Ocr.OcrGpuModel ocrCard, IAppText text)
    : DocumentLibraryTextBase(text)
{
    /// <inheritdoc />
    public override string Extraction(CatalogModel model, int pages, long cardBytes) => EstimateText.Extraction(Text, model, reader.Estimate(model, pages, cardBytes));

    /// <inheritdoc />
    protected override bool CardFellBack() => ocrCard.TakeFailureNotice();
}
