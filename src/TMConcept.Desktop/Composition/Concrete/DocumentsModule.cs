using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Keys;
using TMConcept.Core.Localization;
using TMConcept.Core.Models;
using TMConcept.Core.Notifications;
using TMConcept.Core.Paths;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;
using TMConcept.Core.Settings;
using TMConcept.Core.Templates;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Logging;
using TMConcept.Desktop.Music;
using TMConcept.Desktop.Notifications;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Paths;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;
using TMConcept.Storage.Backup;
using TMConcept.Storage.Crypto;
using TMConcept.Storage.Database;
using TMConcept.Storage.Keys;
using TMConcept.Storage.Stores;

namespace TMConcept.Desktop.Composition;

/// <summary>
/// "Belgelerim" and the sources of the concept page (0.1.21; 0.1.88, big classes 3: was DesktopServices.AddDocuments): the readers of each
/// file kind, the web page and Wikipedia fetchers, the meaning model and the keyword search, the local OCR (0.1.25) and PDFium (0.1.27).
/// </summary>
public sealed class DocumentsModule : IServiceModule
{
    /// <inheritdoc />
    public void Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<IConceptSource, TopicConceptSource>();
        services.AddSingleton<IConceptSource, IdeaConceptSource>();
        services.AddSingleton<IConceptSource, Core.Documents.DocumentConceptSource>();
        services.AddSingleton<TMConcept.Documents.Web.INetworkAddressPolicy, TMConcept.Documents.Web.PublicNetworkPolicy>();
        services.AddSingleton(s => TMConcept.Documents.Web.DocumentTransport.Network(s.GetRequiredService<TMConcept.Documents.Web.INetworkAddressPolicy>()));
        services.AddSingleton<TMConcept.Documents.Extractors.ITextFileReader, TMConcept.Documents.Extractors.TextFileReader>();
        services.AddSingleton<Core.Documents.IDocumentExtractor, TMConcept.Documents.Extractors.PdfExtractor>();
        services.AddSingleton<Core.Documents.IDocumentExtractor, TMConcept.Documents.Extractors.DocxExtractor>();
        services.AddSingleton<Core.Documents.IDocumentExtractor, TMConcept.Documents.Extractors.PlainTextExtractor>();
        services.AddSingleton<Core.Documents.IDocumentExtractor, TMConcept.Documents.Extractors.MarkdownExtractor>();
        services.AddSingleton<Core.Documents.IDocumentFetcher>(s => s.GetRequiredService<TMConcept.Documents.Web.WebPageFetcher>());
        services.AddSingleton<Core.Documents.IDocumentFetcher>(s => s.GetRequiredService<TMConcept.Documents.Web.WikipediaFetcher>());
        services.AddSingleton<TMConcept.Documents.Embeddings.E5Embedder>();
        services.AddSingleton<Core.Documents.IDocumentEmbedder>(s => s.GetRequiredService<TMConcept.Documents.Embeddings.E5Embedder>());
        services.AddSingleton<Core.Components.IComponentSource, TMConcept.Documents.Embeddings.E5ComponentSource>();
        services.AddSingleton<Core.Documents.IPassageRanker, Core.Documents.Bm25Ranker>();
        services.AddSingleton<Core.Documents.IPassageRanker, Core.Documents.CosineRanker>();

        // 0.1.25: the local OCR of scanned pages (an optional component) and its image decoder.
        services.AddSingleton<TMConcept.Documents.Ocr.IPageImageDecoder, Documents.SkiaPageImageDecoder>();
        services.AddSingleton<TMConcept.Documents.Ocr.LocalOcrEngine>();
        services.AddSingleton<TMConcept.Documents.Ocr.ILocalOcrEngine>(s => s.GetRequiredService<TMConcept.Documents.Ocr.LocalOcrEngine>());
        services.AddSingleton<Core.Components.IComponentSource, TMConcept.Documents.Ocr.LocalOcrComponentSource>();

        // 0.1.27: PDFium draws PDF pages (a component) for OCR and vision models; DirectML runs the local OCR on a free graphics card (Windows).
        services.AddSingleton<TMConcept.Documents.Pdf.IPdfiumStore, TMConcept.Documents.Pdf.PdfiumStore>();
        services.AddSingleton<TMConcept.Documents.Pdf.IPdfPageRenderer, TMConcept.Documents.Pdf.PdfiumRenderer>();
        services.AddSingleton<TMConcept.Documents.Pdf.IPageImageEncoder, Documents.SkiaPageImageEncoder>();
        services.AddSingleton<Core.Components.IComponentSource, TMConcept.Documents.Pdf.PdfiumComponentSource>();
        services.AddSingleton<TMConcept.Documents.Ocr.IDirectMlRuntimeStore, TMConcept.Documents.Ocr.DirectMlRuntimeStore>();
        services.AddSingleton<Core.Components.IComponentSource, TMConcept.Documents.Ocr.DirectMlRuntimeComponentSource>();
        services.AddSingleton<TMConcept.Documents.Ocr.DirectMlOcrNetworkFactory>();
        services.AddSingleton<TMConcept.Documents.Ocr.IGpuOcrNetworkFactory>(s => s.GetRequiredService<TMConcept.Documents.Ocr.DirectMlOcrNetworkFactory>());
        services.AddSingleton<TMConcept.Documents.Ocr.OcrGpuModel>();
    }
}
