using Microsoft.Extensions.Logging;
using TMConcept.Core.Documents;
using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Runs;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Work;

namespace TMConcept.Desktop.Documents;

/// <inheritdoc cref="IPageReadEngines" />
public sealed class PageReadEngines(IComponentInstallFlow installs, IDocumentTextReader reader, IStepModelResolver resolver, ISpendingMeter spending,
    global::TMConcept.Documents.Ocr.LocalOcrEngine ocr, IModelCatalog catalog, global::TMConcept.Documents.Pdf.IPdfiumStore pdfium,
    global::TMConcept.Documents.Ocr.IDirectMlRuntimeStore cardRuntime, IOcrAccelerationSetting ocrSetting, IAppText text, ILogger<PageReadEngines> logger)
    : PageReadEnginesBase
{
    // The optional parts are offered once per app run (one engine part per document library).
    private bool _extrasOffered;

    /// <summary>The local OCR's catalog entry.</summary>
    private CatalogModel? LocalOcr => catalog.Find(ModelProviders.Local, Core.Documents.PageTextEngines.LocalOcrId);

    /// <inheritdoc />
    public override CatalogModel? TextModel(StepPickerViewModel? picker) => picker is not null ? picker.Model(PipelineSteps.DocumentText) ?? LocalOcr : null;

    /// <inheritdoc />
    public override async Task<PageEngine?> StartAsync(StepPickerViewModel? picker, Guid profile, string name, int pages, ICollection<string> notes,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notes);
        if (picker is null)
        {
            return null;
        }

        if (picker.Model(PipelineSteps.DocumentText) is null)
        {
            // 0.1.27: nothing chosen: the local OCR reads the pages (free, on this computer), installed with the PDF renderer after one question.
            if (LocalOcr is not { } fallback)
            {
                return null;
            }

            if (!ocr.Ready)
            {
                // One question: the OCR with its optional parts (the PDF renderer, the graphics card runtime), which are then not offered
                // again in this run. If only an optional part fails, the OCR still reads (PdfPig's images, the processor). With the OCR
                // already installed, the optional parts get their own question with its own text (OfferExtrasAsync).
                var extras = await ExtrasAsync(card: true, cancellationToken).ConfigureAwait(true);
                _extrasOffered = true;
                var purpose = extras.Contains(Core.Documents.PageTextEngines.OcrGpuComponent) ? "install.purpose.document_text_card" : "install.purpose.document_text";
                var outcome = await installs.EnsureAsync([Core.Documents.PageTextEngines.LocalOcrComponent, .. extras], purpose, null, cancellationToken)
                    .ConfigureAwait(true);
                if (!ocr.Ready)
                {
                    notes.Add(outcome.Reason.Length > 0 ? outcome.Reason : text["install.cancelled"]);
                    return null;
                }
            }

            logger.LogInformation("No engine is chosen for scanned pages; the local OCR reads them");
            return await StartLocalOcrAsync(fallback.Name, cancellationToken).ConfigureAwait(true);
        }

        if (!await picker.PrepareAsync([PipelineSteps.DocumentText], "install.purpose.document_text", cancellationToken).ConfigureAwait(true))
        {
            notes.Add(picker.Status.Length > 0 ? picker.Status : text["install.cancelled"]);
            return null;
        }

        var model = await resolver.ResolveAsync(PipelineSteps.DocumentText, picker.Choice(PipelineSteps.DocumentText), cancellationToken).ConfigureAwait(true);
        if (Core.Documents.PageTextEngines.IsLocalOcr(model.Model))
        {
            return await StartLocalOcrAsync(model.Model.Name, cancellationToken).ConfigureAwait(true);
        }

        await OfferExtrasAsync(card: false, cancellationToken).ConfigureAwait(true);
        var vision = await reader.StartAsync(profile, model, name, pages, cancellationToken).ConfigureAwait(true);
        return new PageEngine(vision, vision, model.Model.Name);
    }

    /// <inheritdoc />
    protected override async Task FinishAsync(PageEngine engine, RunStatus status, string error)
    {
        (engine.Recognizer as IDisposable)?.Dispose();
        if (engine.Vision is { } vision)
        {
            await reader.FinishAsync(vision, status, error).ConfigureAwait(true);
            await spending.RefreshAsync().ConfigureAwait(true);
        }
    }

    /// <summary>The local OCR made ready: the optional parts are offered first (<see cref="OfferExtrasAsync"/>), then its models are loaded.</summary>
    private async Task<PageEngine> StartLocalOcrAsync(string name, CancellationToken token)
    {
        await OfferExtrasAsync(card: true, token).ConfigureAwait(true);

        // Loading the two models reads files: off the interface thread.
        var local = await Task.Run(ocr.Create, token).ConfigureAwait(true);
        return new PageEngine(local, null, name);
    }

    /// <summary>
    /// The optional parts of reading scanned pages, in one question, once per run (0.1.27): the PDF renderer when this computer has a build and
    /// it is not installed, and for the local OCR (<paramref name="card"/>) its graphics card runtime (Windows with a card, "Text recognition"
    /// Automatic). Declining, or a failed download, keeps the reading going without them (PdfPig's images, the processor); it is not asked
    /// again until the app starts again.
    /// </summary>
    private async Task OfferExtrasAsync(bool card, CancellationToken token)
    {
        if (_extrasOffered)
        {
            return;
        }

        var codes = await ExtrasAsync(card, token).ConfigureAwait(true);
        if (codes.Count == 0)
        {
            return;
        }

        _extrasOffered = true;
        var outcome = await installs.EnsureAsync(codes, codes.Contains(Core.Documents.PageTextEngines.OcrGpuComponent) ? "install.purpose.ocr_card"
            : "install.purpose.pdf_renderer", null, token).ConfigureAwait(true);
        if (!outcome.Ready)
        {
            logger.LogInformation("Not installed for reading scanned pages: {Components}; the reading goes on without them", string.Join(", ", codes));
        }
    }

    /// <summary>
    /// The optional parts of reading scanned pages that are not installed yet: the PDF renderer when this computer has a build, and for the
    /// local OCR (<paramref name="card"/>) its graphics card runtime (Windows with a card, "Text recognition" Automatic).
    /// </summary>
    private async Task<List<string>> ExtrasAsync(bool card, CancellationToken token)
    {
        var codes = new List<string>();
        if (pdfium.Supported && !pdfium.Ready)
        {
            codes.Add(Core.Documents.PageTextEngines.PdfRendererComponent);
        }

        if (card && ocrSetting.Value == OcrAcceleration.Automatic && !cardRuntime.Ready && await Task.Run(() => cardRuntime.Supported, token).ConfigureAwait(true))
        {
            codes.Add(Core.Documents.PageTextEngines.OcrGpuComponent);
        }

        return codes;
    }
}
