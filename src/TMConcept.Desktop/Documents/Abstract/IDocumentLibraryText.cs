using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The words of the document library (big classes 2: a part of <see cref="DocumentLibraryViewModel"/>), in the interface language: a document's
/// line and problem, its pages, a refusal, the progress of an add, the lines of a waiting PDF and of a document's missing pages with their
/// estimates (pages, price, rough time), and the notes of an add or a read.
/// </summary>
public interface IDocumentLibraryText
{
    /// <summary>"PDF · 700 pages · 1 240 passages · 12.4 MB · tr".</summary>
    string Info(SourceDocument document);

    /// <summary>
    /// The problem of a document (empty when none): nothing could be read, it was cut, and while its pages are not known (<paramref name="pagesKnown"/>
    /// false; otherwise the pages line says it) its pages without text.
    /// </summary>
    string Problem(SourceDocument document, bool pagesKnown);

    /// <summary>"Pages read: 680 of 700 · 20 still to read · 120 read from images" (empty when not known).</summary>
    string PagesLine(DocumentPageState state);

    /// <summary>The user's text for a rejected document.</summary>
    string Reason(DocumentRejectedException error);

    /// <summary>What an add or a read is doing now ("Reading page 12 of 700 of …").</summary>
    string Progress(DocumentProgress progress);

    /// <summary>Fills a picked PDF's lines: its pages and size, and how much of it looks scanned.</summary>
    void Describe(DocumentImportViewModel row);

    /// <summary>
    /// A waiting PDF's estimate with the engine <paramref name="model"/> (none chosen: said): the reading time of its pages, and when its image
    /// pages are read, their price and rough time; a page range that is not one of its file is the red line.
    /// </summary>
    void Estimate(DocumentImportViewModel row, CatalogModel? model, long cardBytes);

    /// <summary>A document's "Read missing pages" button and estimate with the engine <paramref name="model"/> (none chosen: said).</summary>
    void Estimate(DocumentRowViewModel row, CatalogModel? model, long cardBytes);

    /// <summary>The estimate of reading <paramref name="pages"/> image pages with <paramref name="model"/> (price and rough time).</summary>
    string Extraction(CatalogModel model, int pages, long cardBytes);

    /// <summary>The notes of an add or a read of missing pages: pages read and by what, pages reused, a stop, pages left unread.</summary>
    IReadOnlyList<string> Notes(DocumentAddResult result, PageEngine? engine);
}
