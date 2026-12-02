using System.Globalization;
using TMConcept.Core.Documents;
using TMConcept.Core.Models;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Documents;

/// <summary>
/// The library's words (<see cref="IDocumentLibraryText"/>) from the language file; a subclass estimates an engine's reading and says when the
/// graphics card failed and the processor read the pages.
/// </summary>
public abstract class DocumentLibraryTextBase(IAppText text) : IDocumentLibraryText
{
    /// <summary>Seconds a text page takes to read on this computer, at least and at most (an estimate).</summary>
    private const double PageSecondsMin = 0.02;

    private const double PageSecondsMax = 0.15;

    /// <summary>The interface texts.</summary>
    protected IAppText Text { get; } = text;

    /// <inheritdoc />
    public string Info(SourceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var parts = new List<string> { Text["documents.kind." + document.Kind.ToString().ToLowerInvariant()] };
        if (document.Pages > 0)
        {
            parts.Add(Text.Format("documents.pages", document.Pages));
        }

        parts.Add(Text.Format("documents.passages", document.Chunks));
        parts.Add(Megabytes(document.Bytes));
        if (document.Kind == DocumentKind.Wikipedia && document.Language.Length > 0)
        {
            parts.Add(document.Language);
        }

        return string.Join(" · ", parts);
    }

    /// <inheritdoc />
    public string Problem(SourceDocument document, bool pagesKnown)
    {
        ArgumentNullException.ThrowIfNull(document);

        // 0.1.25: with its pages known only that nothing could be read, or that it was cut; the pages line says the rest.
        return document.Status == DocumentStatus.NoText
            ? Text[document.Kind == DocumentKind.Pdf ? "documents.problem.scan" : "documents.problem.empty"]
            : document.StatusDetail == "cut" ? Text["documents.problem.cut"]
            : !pagesKnown && document.Kind == DocumentKind.Pdf && document.PagesWithoutText > 0 ? Text.Format("documents.problem.image_pages", document.PagesWithoutText)
            : string.Empty;
    }

    /// <inheritdoc />
    public string PagesLine(DocumentPageState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!state.Known)
        {
            return string.Empty;
        }

        var line = state.Missing.Count == 0
            ? Text.Format("documents.pages.state", state.Ready, state.Pages)
            : Text.Format("documents.pages.state_missing", state.Ready, state.Pages, state.Missing.Count);
        return line + (state.Recognized > 0 ? Text.Format("documents.pages.state_recognized", state.Recognized) : string.Empty);
    }

    /// <inheritdoc />
    public string Reason(DocumentRejectedException error)
    {
        ArgumentNullException.ThrowIfNull(error);
        var key = "documents.fail." + error.Code;
        return Text.Has(key) ? Text.Format(key, error.Detail) : Text.Format("documents.fail.unreadable", error.Detail.Length > 0 ? error.Detail : error.Message);
    }

    /// <inheritdoc />
    public string Progress(DocumentProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        return progress.Stage switch
        {
            DocumentStage.Embedding when progress.Total > 0 => Text.Format("documents.stage.embedding_count", progress.Name, progress.Done, progress.Total),
            DocumentStage.Extracting when progress.Total > 0 => Text.Format("documents.stage.extracting_count", progress.Name, Math.Min(progress.Done + 1, progress.Total),
                progress.Total),
            _ => Text.Format("documents.stage." + progress.Stage.ToString().ToLowerInvariant(), progress.Name),
        };
    }

    /// <inheritdoc />
    public void Describe(DocumentImportViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        var probe = row.Probe;
        row.Info = Text.Format("documents.import.info", probe.Pages, Megabytes(row.Bytes));
        row.Scanned = probe.HasImagePages ? Text.Format("documents.import.scanned", probe.ImagePagesAbout(probe.Pages), probe.Pages) : string.Empty;
    }

    /// <inheritdoc />
    public void Estimate(DocumentImportViewModel row, CatalogModel? model, long cardBytes)
    {
        ArgumentNullException.ThrowIfNull(row);
        row.CanExtract = model is not null;
        if (!row.RangeValid)
        {
            row.Estimate = Text.Format("documents.import.pages.invalid", row.Probe.Pages);
            row.EstimateIsError = true;
            return;
        }

        var pages = row.PagesChosen;
        var lines = new List<string>
        {
            Text.Format("documents.import.reading", pages, EstimateText.Time(Text, TimeSpan.FromSeconds(pages * PageSecondsMin), TimeSpan.FromSeconds(pages * PageSecondsMax))),
        };
        if (row.HasImagePages)
        {
            lines.Add(model is null
                ? Text["documents.import.extract.none"]
                : row.Extract
                    ? Text.Format("documents.import.extract.estimate", row.ImagePages, model.Name, Extraction(model, row.ImagePages, cardBytes))
                    : string.Empty);
        }

        row.Estimate = string.Join("\n", lines.Where(l => l.Length > 0));
        row.EstimateIsError = false;
    }

    /// <inheritdoc />
    public void Estimate(DocumentRowViewModel row, CatalogModel? model, long cardBytes)
    {
        ArgumentNullException.ThrowIfNull(row);
        row.CanReadMissing = model is not null;
        row.ReadMissingEstimate = model is null
            ? Text["documents.pages.read_missing.none"]
            : Text.Format("documents.pages.read_missing.estimate", row.MissingCount, model.Name, Extraction(model, row.MissingCount, cardBytes));
    }

    /// <inheritdoc />
    public abstract string Extraction(CatalogModel model, int pages, long cardBytes);

    /// <inheritdoc />
    public IReadOnlyList<string> Notes(DocumentAddResult result, PageEngine? engine)
    {
        ArgumentNullException.ThrowIfNull(result);
        var notes = new List<string>();
        var title = result.Document.Title;
        if (result.PagesRecognized > 0)
        {
            notes.Add(Text.Format("documents.added_pages_read", title, result.PagesRecognized, engine?.Name ?? string.Empty, Text.Usd(engine?.Vision?.Run.ActualUsd ?? 0)));
        }

        if (result.PagesReused > 0)
        {
            notes.Add(Text.Format("documents.pages.reused", title, result.PagesReused));
        }

        if (result.RecognitionStopped.Length > 0)
        {
            notes.Add(Text.Format("documents.extract_stopped", title, ProviderErrors.Text(Text, result.RecognitionStopped)));
        }
        else if (result.PagesUnread > result.PagesUnsupported)
        {
            notes.Add(Text.Format("documents.added_pages_unread", title, result.PagesUnread - result.PagesUnsupported));
        }

        if (result.PagesUnsupported > 0)
        {
            notes.Add(Text.Format("documents.pages.unsupported", title, result.PagesUnsupported));
        }

        if (CardFellBack())
        {
            // Once per run: the graphics card failed and the processor read the pages (the reason is in the log).
            notes.Add(Text["documents.ocr.gpu_fallback"]);
        }

        return notes;
    }

    /// <summary>Whether the graphics card failed in this run and the processor read the pages (said once).</summary>
    protected abstract bool CardFellBack();

    private static string Megabytes(long bytes) => bytes < 1_000_000
        ? Math.Max(1, (int)Math.Round(bytes / 1000.0)).ToString(CultureInfo.InvariantCulture) + " KB"
        : (bytes / 1_000_000.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
}
