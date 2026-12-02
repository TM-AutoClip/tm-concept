using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Documents;
using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Runs;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.DiskSpace;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.Work;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// "Belgelerim" of the open profile (0.1.21): the documents added in this profile, adding files (PDF, Word, text, Markdown), a web address or
/// a Wikipedia article (by address, or by title in a chosen language), deleting one (its copy for good, through the storage
/// manager, so nothing is removed while work runs), and installing the meaning model (only after the confirmation with the download list).
/// Every failure is shown on the panel in the user's language and logged. One add at a time.
/// 0.1.24: a picked PDF first waits in <see cref="Pending"/> with its page count, how much of it looks scanned, a page range to add and
/// whether its image pages are read by the page's text extraction model (<see cref="PipelineSteps.DocumentText"/>), each with its estimate
/// (pages, price, rough time); "Add" then reads it page by page, the progress also in the activity line.
/// 0.1.25: the engine of "Text from scanned pages" may be the local OCR (free, on this computer) or a vision model (local or online), chosen
/// apart from the model that writes the concepts; a PDF's row says which of its pages are read and kept and offers to read only the missing
/// ones (<see cref="ReadMissingAsync"/>); pages read before (another range of the file, a canceled add) are reused and said.
/// 0.1.27: fully automatic. With no engine chosen for "Text from scanned pages" the local OCR reads them (free, on this computer); PDFium is
/// installed with the engine (one confirmation) and draws every page that has no usable text; the local OCR's graphics card runtime is
/// offered once after it (Windows, "Text recognition" Automatic; declining keeps the processor). Before concepts are written or topics found,
/// the missing pages of the documents used are read first (<see cref="ReadMissingBeforeUseAsync"/>; an online engine asks first with its
/// estimate; pages that could not be read, and a declined engine install, are not tried again before every run); pages read before are never
/// read again. With the local OCR already installed, its optional parts get their own question (one per app run).
/// </summary>
public sealed partial class DocumentLibraryViewModel(ICurrentProfile session, IDocumentLibrary library, IDiskCleaner cleaner, IConfirmDialog confirm,
    IComponentInstallFlow installs, IFileDialogs dialogs, IActivityLog activity, IAppText text, ILogger<DocumentLibraryViewModel> logger,
    IDocumentTextReader reader, IStepModelResolver resolver, IVramProbe vram, IWorkStatus work, ISpendingMeter spending, TMConcept.Documents.Ocr.LocalOcrEngine ocr,
    IModelCatalog catalog, TMConcept.Documents.Pdf.IPdfiumStore pdfium, TMConcept.Documents.Ocr.IDirectMlRuntimeStore cardRuntime,
    TMConcept.Documents.Ocr.OcrGpuModel ocrCard, IOcrAccelerationSetting ocrSetting)
    : ViewModelBase
{
    /// <summary>Seconds a text page takes to read on this computer, at least and at most (an estimate).</summary>
    private const double PageSecondsMin = 0.02;

    private const double PageSecondsMax = 0.15;

    private readonly List<string> _notes = [];
    private CancellationTokenSource? _cancel;
    private Func<StepPickerViewModel?>? _picker;
    private readonly Dictionary<Guid, int> _tried = [];
    private long? _card;
    private bool _extrasOffered;
    private bool _engineDeclined;

    /// <summary>PDFs picked and waiting for the user's choice of pages and text extraction (0.1.24).</summary>
    public ObservableCollection<DocumentImportViewModel> Pending { get; } = [];

    /// <summary>Whether a PDF waits to be added.</summary>
    public bool HasPending => Pending.Count > 0;

    /// <summary>The profile's documents, the newest first.</summary>
    public ObservableCollection<DocumentRowViewModel> Documents { get; } = [];

    /// <summary>The panel is open.</summary>
    [ObservableProperty]
    public partial bool Open { get; set; }

    /// <summary>A web address or a Wikipedia address or title.</summary>
    [ObservableProperty]
    public partial string Address { get; set; } = string.Empty;

    /// <summary>The language of a Wikipedia title ("tr", "en", …).</summary>
    [ObservableProperty]
    public partial string WikipediaLanguage { get; set; } = "tr";

    /// <summary>Something is being added (or the meaning model works).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle))]
    public partial bool Busy { get; set; }

    /// <summary>Nothing is being added.</summary>
    public bool Idle => !Busy;

    /// <summary>What is being done now.</summary>
    [ObservableProperty]
    public partial string Progress { get; set; } = string.Empty;

    /// <summary>What the last action did, or why it failed.</summary>
    [ObservableProperty]
    public partial string Status { get; set; } = string.Empty;

    /// <summary>The status line is red.</summary>
    [ObservableProperty]
    public partial bool StatusIsError { get; set; }

    /// <summary>Whether the meaning model is installed.</summary>
    public bool EmbedderReady => library.Embedder.Ready;

    /// <summary>The line about the search ("meaning search on" or "keyword search; install the meaning model").</summary>
    public string SearchLine => text[EmbedderReady ? "documents.search.meaning" : "documents.search.keyword"];

    /// <summary>Whether the profile has a document that can be searched.</summary>
    public bool HasReady => Documents.Any(d => d.Ready);

    /// <summary>"3 documents".</summary>
    public string Header => text.Format("documents.header", Documents.Count);

    /// <summary>Whether the list is empty.</summary>
    public bool IsEmpty => Documents.Count == 0;

    /// <summary>The documents changed (added, deleted, another profile, the meaning model installed).</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// The ticked documents that are ready or have pages still to read (0.1.27: those are read before the run; empty = none ticked: every
    /// ready one is used).
    /// </summary>
    public IReadOnlyList<Guid> Chosen => Documents.Where(d => d.Checked && (d.Ready || d.HasMissing)).Select(d => d.Id).ToList();

    /// <summary>Whether a document is ready or can become ready by reading its missing pages (0.1.27).</summary>
    public bool HasUsable => Documents.Any(d => d.Ready || d.HasMissing);

    /// <summary>
    /// The documents a run uses once the missing pages were read (0.1.27): the ticked ones that are ready (empty = none ticked: every ready
    /// one is used).
    /// </summary>
    public IReadOnlyList<Guid> ReadyChosen => Documents.Where(d => d.Checked && d.Ready).Select(d => d.Id).ToList();

    /// <summary>Whether a run has something to read: a ticked document that is ready, or, with none ticked, any ready document (0.1.27).</summary>
    public bool ReadyForRun => Documents.Any(d => d.Checked) ? Documents.Any(d => d.Checked && d.Ready) : HasReady;

    /// <summary>
    /// Reads the missing pages of the documents a run uses (the ticked ones, or every one when none is ticked) before concepts are written or
    /// topics found (0.1.27), with the engine of "Text from scanned pages" (the local OCR when none is chosen); the progress is in the panel
    /// and the activity line, the outcome in the panel's notes. Pages read before are never read again. An online engine (it costs money and
    /// sends the pages away) asks first with its estimate; declined, the run goes on with the pages already read. Pages this pass tried in
    /// this app run and could not read, and an engine install the user declined, are not tried again before every run (the row's "Read
    /// missing pages" still does). False only when <paramref name="cancellationToken"/> was cancelled; a declined install, a stop or a
    /// failure lets the run go on with the pages there are. The caller makes sure the library is not busy (<see cref="Busy"/>).
    /// </summary>
    public async Task<bool> ReadMissingBeforeUseAsync(CancellationToken cancellationToken)
    {
        var used = Documents.Where(d => d.Checked).ToList();
        var rows = (used.Count > 0 ? used : Documents.ToList())
            .Where(r => r.HasMissing && r.Document.Kind == DocumentKind.Pdf && !(_tried.TryGetValue(r.Id, out var left) && r.MissingCount <= left)).ToList();
        if (rows.Count == 0 || TextModel is not { } model || Busy)
        {
            return !cancellationToken.IsCancellationRequested;
        }

        if (_engineDeclined)
        {
            logger.LogInformation("{Pages} pages are still to read; the engine's install was declined in this run, so they are not read before the run",
                rows.Sum(r => r.MissingCount));
            return !cancellationToken.IsCancellationRequested;
        }

        var pages = rows.Sum(r => r.MissingCount);
        if (model.Origin != ModelOrigin.Local)
        {
            var estimate = EstimateText.Extraction(text, model, reader.Estimate(model, pages, _card ?? 0));
            var answer = await confirm.AskAsync(text["documents.pages.online.title"], text.Format("documents.pages.online.message", pages, rows.Count, model.Name, estimate),
                text["documents.pages.online.confirm"], danger: false, cancelText: text["documents.pages.online.skip"]).ConfigureAwait(true);
            if (!answer.Confirmed)
            {
                logger.LogInformation("The online reading of {Pages} missing pages before the run was declined", pages);
                Say(text.Format("documents.pages.online.declined", pages), error: false);
                return !cancellationToken.IsCancellationRequested;
            }
        }

        logger.LogInformation("{Documents} documents have {Pages} pages still to read; they are read before the run", rows.Count, pages);
        activity.Add(ActivityLevel.Info, text.Format("documents.pages.reading_before_use", pages, rows.Count));
        await RunAsync(rows.Select(row => (row.Title, (Func<Guid, IProgress<DocumentProgress>, CancellationToken, Task<DocumentAddResult>>)(
            (profile, progress, token) => ReadMissingOneAsync(profile, row, progress, token, automatic: true)))).ToList(), countAdded: false, outer: cancellationToken)
            .ConfigureAwait(true);
        if (cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        Tried(rows.Select(r => r.Id));
        return true;
    }

    /// <summary>The model choice of the page (the text extraction step is read from it).</summary>
    public void UsePicker(Func<StepPickerViewModel?> picker) => _picker = picker;

    /// <summary>Opens or closes the panel.</summary>
    [RelayCommand]
    public void Toggle() => Open = !Open;

    /// <summary>Closes the panel.</summary>
    [RelayCommand]
    public void Close() => Open = false;

    /// <summary>Reads the open profile's documents again.</summary>
    public async Task LoadAsync()
    {
        var profile = session.Profile;
        var ticked = Documents.Where(d => d.Checked).Select(d => d.Id).ToHashSet();
        IReadOnlyList<SourceDocument> documents = profile is null ? [] : await library.ListAsync(profile.Id, CancellationToken.None).ConfigureAwait(true);
        var states = profile is null
            ? new Dictionary<Guid, DocumentPageState>()
            : await library.PageStatesAsync(profile.Id, documents, CancellationToken.None).ConfigureAwait(true);
        if (session.Profile?.Id != profile?.Id)
        {
            return;
        }

        foreach (var row in Documents)
        {
            row.PropertyChanged -= OnRow;
        }

        Documents.Clear();
        foreach (var document in documents)
        {
            var state = states.GetValueOrDefault(document.Id) ?? DocumentPageState.Unknown;
            var row = new DocumentRowViewModel(document, Info(document), state.Known ? NoTextProblem(document) : Problem(document))
            {
                Checked = ticked.Contains(document.Id),
                Pages = state,
                PagesLine = PagesLine(state),
                ReadMissingText = text.Format("documents.pages.read_missing", state.Missing.Count),
            };
            row.PropertyChanged += OnRow;
            Documents.Add(row);
        }

        RefreshRows();
        Raise();
    }

    /// <summary>Another profile: its documents are read, the last lines are forgotten.</summary>
    public async Task ProfileChangedAsync()
    {
        Cancel();
        Status = string.Empty;
        StatusIsError = false;
        Address = string.Empty;
        DiscardPending();
        WikipediaLanguage = session.Profile?.ContentLanguage is { Length: 2 } language ? language : text.Language;
        foreach (var row in Documents)
        {
            row.PropertyChanged -= OnRow;
        }

        Documents.Clear();
        await LoadAsync().ConfigureAwait(true);
    }

    /// <summary>Stops a running add (what was saved stays).</summary>
    [RelayCommand]
    public void Cancel() => _cancel?.Cancel();

    /// <summary>Picks files: Word, text and Markdown files are added at once, PDFs wait in <see cref="Pending"/> for their pages and text extraction.</summary>
    [RelayCommand]
    public async Task PickFilesAsync()
    {
        var patterns = library.Extensions.Select(e => "*" + e).ToList();
        var files = await dialogs.OpenManyAsync("documents.pick", "documents.filter", patterns, multiple: true).ConfigureAwait(true);
        var pdfs = files.Where(f => string.Equals(Path.GetExtension(f), ".pdf", StringComparison.OrdinalIgnoreCase)).ToList();
        await AddFilesAsync(files.Except(pdfs).ToList()).ConfigureAwait(true);
        await StageAsync(pdfs).ConfigureAwait(true);
    }

    /// <summary>
    /// Takes a quick look at each PDF (its pages, how much of it looks scanned) and lets it wait in <see cref="Pending"/> with its estimate; a
    /// file that cannot be added is told at once.
    /// </summary>
    public async Task StageAsync(IReadOnlyList<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (files.Count == 0)
        {
            return;
        }

        var failures = new List<string>();
        foreach (var file in files.Where(f => Pending.All(p => p.File != f)))
        {
            try
            {
                var probe = await library.ProbeAsync(file, CancellationToken.None).ConfigureAwait(true);
                var row = new DocumentImportViewModel(file, probe, new FileInfo(file).Length);
                row.Info = text.Format("documents.import.info", probe.Pages, Megabytes(row.Bytes));
                row.Scanned = probe.HasImagePages ? text.Format("documents.import.scanned", probe.ImagePagesAbout(probe.Pages), probe.Pages) : string.Empty;
                row.Extract = probe.HasImagePages && TextModel is not null;
                row.PropertyChanged += OnPending;
                Pending.Add(row);
                logger.LogInformation("A PDF waits to be added: {Pages} pages, {Without} of {Sampled} sampled pages without text", probe.Pages,
                    probe.SampledWithoutText, probe.Sampled);
            }
            catch (DocumentRejectedException ex)
            {
                logger.LogWarning("A document was not added ({Code})", ex.Code);
                failures.Add(Path.GetFileName(file) + ": " + Reason(ex));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogError(ex, "A PDF could not be looked at");
                failures.Add(Path.GetFileName(file) + ": " + ex.Message);
            }
        }

        if (failures.Count > 0)
        {
            Say(string.Join("\n", failures), error: true);
        }

        if (Pending.Count > 0 && _card is null)
        {
            _card = (await vram.MeasureAsync(null, CancellationToken.None).ConfigureAwait(true)).TotalBytes;
        }

        RefreshPending();
        OnPropertyChanged(nameof(HasPending));
    }

    /// <summary>The estimates of the waiting PDFs and of the documents' missing pages again (the text extraction engine may have changed).</summary>
    public void RefreshPending()
    {
        foreach (var row in Pending)
        {
            Estimate(row);
        }

        RefreshRows();
    }

    /// <summary>
    /// Reads only the pages of <paramref name="row"/>'s PDF that are still to read (0.1.25), with the engine of "Text from scanned pages" (the
    /// local OCR is installed after its question, a vision model's run is counted); the pages read before are reused, the document's passages
    /// are cut again.
    /// </summary>
    [RelayCommand]
    public async Task ReadMissingAsync(DocumentRowViewModel? row)
    {
        if (row is null || !row.HasMissing || Busy)
        {
            return;
        }

        if (TextModel is null)
        {
            Say(text["documents.pages.read_missing.none"], error: true);
            return;
        }

        await RunAsync([(row.Title, (Func<Guid, IProgress<DocumentProgress>, CancellationToken, Task<DocumentAddResult>>)(
            (profile, progress, token) => ReadMissingOneAsync(profile, row, progress, token, automatic: false)))], countAdded: false).ConfigureAwait(true);
        Tried([row.Id]);
    }

    /// <summary>Adds the waiting PDFs as chosen (a page range that is not one of its file stops it with the reason).</summary>
    [RelayCommand]
    public Task AddPendingAsync()
    {
        if (Pending.FirstOrDefault(p => !p.RangeValid) is { } wrong)
        {
            Say(text.Format("documents.import.fix_pages", wrong.Name), error: true);
            return Task.CompletedTask;
        }

        var rows = Pending.ToList();
        DiscardPending();
        return RunAsync(rows.Select(row => (row.Name, (Func<Guid, IProgress<DocumentProgress>, CancellationToken, Task<DocumentAddResult>>)(
            (profile, progress, token) => AddPendingAsync(profile, row, progress, token)))).ToList());
    }

    /// <summary>Lets go of the waiting PDFs.</summary>
    [RelayCommand]
    public void DiscardPending()
    {
        foreach (var row in Pending)
        {
            row.PropertyChanged -= OnPending;
        }

        Pending.Clear();
        OnPropertyChanged(nameof(HasPending));
    }

    /// <summary>Lets go of one waiting PDF.</summary>
    [RelayCommand]
    public void RemovePending(DocumentImportViewModel? row)
    {
        if (row is not null && Pending.Remove(row))
        {
            row.PropertyChanged -= OnPending;
            OnPropertyChanged(nameof(HasPending));
        }
    }

    /// <summary>Adds <paramref name="files"/> one after the other; each one's failure is told and the others go on.</summary>
    public Task AddFilesAsync(IReadOnlyList<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        return RunAsync(files.Select(f => (Path.GetFileName(f), (Func<Guid, IProgress<DocumentProgress>, CancellationToken, Task<DocumentAddResult>>)(
            (profile, progress, token) => library.AddFileAsync(profile, f, progress, token)))).ToList());
    }

    /// <summary>Adds the web page at <see cref="Address"/>.</summary>
    [RelayCommand]
    public Task AddWebAsync() => AddAddressAsync(DocumentKind.Web);

    /// <summary>Adds the Wikipedia article at <see cref="Address"/> (an address, or a title in <see cref="WikipediaLanguage"/>).</summary>
    [RelayCommand]
    public Task AddWikipediaAsync() => AddAddressAsync(DocumentKind.Wikipedia);

    /// <summary>Deletes a document after asking (with its size): its copy for good, its passages from the database.</summary>
    [RelayCommand]
    public async Task DeleteAsync(DocumentRowViewModel? row)
    {
        if (row is null || Busy)
        {
            return;
        }

        var file = row.Document.StoredFile.Length > 0 ? library.FileOf(row.Document) : string.Empty;
        var bytes = file.Length > 0 ? await Task.Run(() => Core.DiskSpace.DiskSizes.Of(file)).ConfigureAwait(true) : 0;
        var answer = await confirm.AskAsync(text["documents.delete.title"], text.Format("documents.delete.message", row.Title,
            Localization.ByteSizeText.Of(bytes, text.Culture)), text["documents.delete"], danger: true).ConfigureAwait(true);
        if (!answer.Confirmed)
        {
            return;
        }

        try
        {
            var item = new DocumentDiskItem(row.Document, session.Profile?.Name ?? string.Empty, library, bytes, file);
            var result = await cleaner.RemoveAsync([item], CancellationToken.None).ConfigureAwait(true);
            if (result.Busy)
            {
                Say(text["storage.busy"], error: true);
            }
            else if (result.Failed.Count > 0)
            {
                Say(text.Format("storage.item_failed", row.Title, result.Failed[0].Reason), error: true);
            }
            else
            {
                Say(text.Format("documents.deleted", row.Title), error: false);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The document could not be deleted");
            Say(text.Format("documents.delete_failed", row.Title, ex.Message), error: true);
        }

        await LoadAsync().ConfigureAwait(true);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Takes away the documents a research run added when the user chose not to keep them (0.1.22): no question (the choice was made on
    /// the section), for good like a delete. Returns the reason when some could not be taken away (empty = all went).
    /// </summary>
    public async Task<string> RemoveAddedAsync(IReadOnlyCollection<Guid> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0 || session.Profile is not { } profile)
        {
            return string.Empty;
        }

        var documents = (await library.ListAsync(profile.Id, CancellationToken.None).ConfigureAwait(true)).Where(d => ids.Contains(d.Id)).ToList();
        var items = documents.Select(d => (Core.DiskSpace.IDiskItem)new DocumentDiskItem(d, profile.Name, library, d.Bytes,
            d.StoredFile.Length > 0 ? library.FileOf(d) : string.Empty)).ToList();
        var reason = string.Empty;
        if (items.Count > 0)
        {
            var result = await cleaner.RemoveAsync(items, CancellationToken.None).ConfigureAwait(true);
            reason = result.Busy ? text["storage.busy"]
                : result.Failed.Count > 0 ? text.Format("storage.item_failed", result.Failed[0].Item.Name, result.Failed[0].Reason)
                : string.Empty;
            logger.LogInformation("Research: {Count} fetched pages the user did not keep were taken away", result.Removed.Count);
        }

        await LoadAsync().ConfigureAwait(true);
        Changed?.Invoke(this, EventArgs.Empty);
        return reason;
    }

    /// <summary>Reads the documents again and tells the sections (research added some).</summary>
    public async Task RefreshAsync()
    {
        await LoadAsync().ConfigureAwait(true);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Installs the meaning model (after the confirmation that lists the download) and then makes the vectors of every passage that has
    /// none yet. Declining changes nothing: the documents stay searchable by their words.
    /// </summary>
    [RelayCommand]
    public async Task InstallEmbedderAsync()
    {
        if (Busy)
        {
            return;
        }

        var outcome = await installs.EnsureAsync([library.Embedder.ComponentCode], "install.purpose.documents", null, CancellationToken.None).ConfigureAwait(true);
        OnPropertyChanged(nameof(EmbedderReady));
        OnPropertyChanged(nameof(SearchLine));
        if (!outcome.Ready)
        {
            if (outcome.Reason.Length > 0)
            {
                Say(outcome.Reason, error: true);
            }

            return;
        }

        await IndexAsync().ConfigureAwait(true);
    }

    /// <summary>Makes the meaning-search vectors of the passages that have none (the model must be installed).</summary>
    public async Task IndexAsync()
    {
        using var cancel = new CancellationTokenSource();
        _cancel = cancel;
        Busy = true;
        try
        {
            var made = await library.EmbedMissingAsync(new Progress<DocumentProgress>(Show), cancel.Token).ConfigureAwait(true);
            Say(text.Format("documents.indexed", made), error: false);
        }
        catch (OperationCanceledException)
        {
            Say(text["documents.index_canceled"], error: false);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            logger.LogError(ex, "The documents' meaning-search vectors could not be made");
            Say(text.Format("documents.index_failed", ex.Message), error: true);
        }
        finally
        {
            _cancel = null;
            Busy = false;
            Progress = string.Empty;
            work.Clear(this);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The user's text for a rejected document.</summary>
    public string Reason(DocumentRejectedException error)
    {
        ArgumentNullException.ThrowIfNull(error);
        var key = "documents.fail." + error.Code;
        return text.Has(key) ? text.Format(key, error.Detail) : text.Format("documents.fail.unreadable", error.Detail.Length > 0 ? error.Detail : error.Message);
    }

    /// <summary>The engine of "Text from scanned pages": the chosen one, or the local OCR when none is chosen (0.1.27).</summary>
    private CatalogModel? TextModel => _picker?.Invoke() is { } picker ? picker.Model(PipelineSteps.DocumentText) ?? LocalOcr : null;

    /// <summary>The local OCR's catalog entry.</summary>
    private CatalogModel? LocalOcr => catalog.Find(ModelProviders.Local, PageTextEngines.LocalOcrId);

    /// <summary>
    /// Remembers how many pages of each document were still missing after a read in this app run (0.1.27): the read before a run skips a
    /// document until more pages are missing than then (pages that cannot be read are not tried again at every press).
    /// </summary>
    private void Tried(IEnumerable<Guid> ids)
    {
        foreach (var id in ids)
        {
            if (Documents.FirstOrDefault(d => d.Id == id) is { HasMissing: true } now)
            {
                _tried[id] = now.MissingCount;
            }
            else
            {
                _tried.Remove(id);
            }
        }
    }

    /// <summary>
    /// Reads the missing pages of one document with the chosen engine (its run ended with the outcome, like an add). A declined engine install
    /// of the read before a run (<paramref name="automatic"/>) is remembered for the app run; one that is made ready forgets it.
    /// </summary>
    private async Task<DocumentAddResult> ReadMissingOneAsync(Guid profile, DocumentRowViewModel row, IProgress<DocumentProgress> progress, CancellationToken token,
        bool automatic)
    {
        var engine = await StartRecognizerAsync(profile, row.Title, row.MissingCount, token).ConfigureAwait(true);
        if (engine is null)
        {
            _engineDeclined |= automatic;
            throw new OperationCanceledException();
        }

        _engineDeclined = false;

        var status = RunStatus.Failed;
        var error = string.Empty;
        try
        {
            var result = await library.ReadMissingAsync(row.Document, new DocumentReadOptions(null, engine.Recognizer), progress, token).ConfigureAwait(true);
            status = RunStatus.Succeeded;
            Tell(result, engine);
            var state = (await library.PageStatesAsync(profile, [result.Document], CancellationToken.None).ConfigureAwait(true))[result.Document.Id];
            _notes.Add(text.Format("documents.pages.done", result.Document.Title, state.Ready, state.Pages));
            return result;
        }
        catch (OperationCanceledException)
        {
            status = RunStatus.Canceled;
            error = "canceled";
            throw;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            throw;
        }
        finally
        {
            await FinishRecognizerAsync(engine, status, error).ConfigureAwait(true);
        }
    }

    /// <summary>Each document row's button and estimate for its missing pages, with the engine chosen now.</summary>
    private void RefreshRows()
    {
        var model = TextModel;
        foreach (var row in Documents.Where(r => r.HasMissing))
        {
            row.CanReadMissing = model is not null;
            row.ReadMissingEstimate = model is null
                ? text["documents.pages.read_missing.none"]
                : text.Format("documents.pages.read_missing.estimate", row.MissingCount, model.Name,
                    EstimateText.Extraction(text, model, reader.Estimate(model, row.MissingCount, _card ?? 0)));
        }
    }

    /// <summary>"Pages read: 680 of 700 · 20 still to read · 120 read from images" (empty when not known).</summary>
    private string PagesLine(DocumentPageState state)
    {
        if (!state.Known)
        {
            return string.Empty;
        }

        var line = state.Missing.Count == 0
            ? text.Format("documents.pages.state", state.Ready, state.Pages)
            : text.Format("documents.pages.state_missing", state.Ready, state.Pages, state.Missing.Count);
        return line + (state.Recognized > 0 ? text.Format("documents.pages.state_recognized", state.Recognized) : string.Empty);
    }

    /// <summary>
    /// Adds one waiting PDF: its page range, and, when its image pages are to be read, the text extraction model made ready (a local one is
    /// installed after its question) and its run started; the run is ended with the add's outcome, so its cost is counted whatever happens.
    /// </summary>
    private async Task<DocumentAddResult> AddPendingAsync(Guid profile, DocumentImportViewModel row, IProgress<DocumentProgress> progress, CancellationToken token)
    {
        var engine = row.Extract && row.HasImagePages ? await StartRecognizerAsync(profile, row.Name, row.ImagePages, token).ConfigureAwait(true) : null;
        var status = RunStatus.Failed;
        var error = string.Empty;
        try
        {
            var result = await library.AddFileAsync(profile, row.File, new DocumentReadOptions(row.Pages, engine?.Recognizer), progress, token).ConfigureAwait(true);
            status = RunStatus.Succeeded;
            Tell(result, engine);
            return result;
        }
        catch (OperationCanceledException)
        {
            status = RunStatus.Canceled;
            error = "canceled";
            throw;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            throw;
        }
        finally
        {
            await FinishRecognizerAsync(engine, status, error).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// The text extraction engine of the page's "Text from scanned pages" step, made ready (a local one is installed after its question): the
    /// local OCR (free, on this computer), or a vision model (local or online) whose run is started so its cost is counted whatever happens;
    /// null when no engine is chosen or the user declined the install (said in the notes).
    /// </summary>
    private async Task<PageEngine?> StartRecognizerAsync(Guid profile, string name, int pages, CancellationToken token)
    {
        if (_picker?.Invoke() is not { } picker)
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
                var extras = await ExtrasAsync(card: true, token).ConfigureAwait(true);
                _extrasOffered = true;
                var purpose = extras.Contains(PageTextEngines.OcrGpuComponent) ? "install.purpose.document_text_card" : "install.purpose.document_text";
                var outcome = await installs.EnsureAsync([PageTextEngines.LocalOcrComponent, .. extras], purpose, null, token).ConfigureAwait(true);
                if (!ocr.Ready)
                {
                    _notes.Add(outcome.Reason.Length > 0 ? outcome.Reason : text["install.cancelled"]);
                    return null;
                }
            }

            logger.LogInformation("No engine is chosen for scanned pages; the local OCR reads them");
            return await StartLocalOcrAsync(fallback.Name, token).ConfigureAwait(true);
        }

        if (!await picker.PrepareAsync([PipelineSteps.DocumentText], "install.purpose.document_text", token).ConfigureAwait(true))
        {
            _notes.Add(picker.Status.Length > 0 ? picker.Status : text["install.cancelled"]);
            return null;
        }

        var model = await resolver.ResolveAsync(PipelineSteps.DocumentText, picker.Choice(PipelineSteps.DocumentText), token).ConfigureAwait(true);
        if (PageTextEngines.IsLocalOcr(model.Model))
        {
            return await StartLocalOcrAsync(model.Model.Name, token).ConfigureAwait(true);
        }

        await OfferExtrasAsync(card: false, token).ConfigureAwait(true);
        var vision = await reader.StartAsync(profile, model, name, pages, token).ConfigureAwait(true);
        return new PageEngine(vision, vision, model.Model.Name);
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
        var outcome = await installs.EnsureAsync(codes, codes.Contains(PageTextEngines.OcrGpuComponent) ? "install.purpose.ocr_card" : "install.purpose.pdf_renderer",
            null, token).ConfigureAwait(true);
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
            codes.Add(PageTextEngines.PdfRendererComponent);
        }

        if (card && ocrSetting.Value == OcrAcceleration.Automatic && !cardRuntime.Ready && await Task.Run(() => cardRuntime.Supported, token).ConfigureAwait(true))
        {
            codes.Add(PageTextEngines.OcrGpuComponent);
        }

        return codes;
    }

    /// <summary>Ends the engine's run (its pages, outcome and cost are saved) and lets the local OCR's models go.</summary>
    private async Task FinishRecognizerAsync(PageEngine? engine, RunStatus status, string error)
    {
        if (engine is null)
        {
            return;
        }

        (engine.Recognizer as IDisposable)?.Dispose();
        if (engine.Vision is { } vision)
        {
            await reader.FinishAsync(vision, status, error).ConfigureAwait(true);
            await spending.RefreshAsync().ConfigureAwait(true);
        }
    }

    /// <summary>The notes of an add or a read of missing pages: pages read and by what, a stop, pages left unread.</summary>
    private void Tell(DocumentAddResult result, PageEngine? engine)
    {
        var title = result.Document.Title;
        if (result.PagesRecognized > 0)
        {
            _notes.Add(text.Format("documents.added_pages_read", title, result.PagesRecognized, engine?.Name ?? string.Empty, text.Usd(engine?.Vision?.Run.ActualUsd ?? 0)));
        }

        if (result.PagesReused > 0)
        {
            _notes.Add(text.Format("documents.pages.reused", title, result.PagesReused));
        }

        if (result.RecognitionStopped.Length > 0)
        {
            _notes.Add(text.Format("documents.extract_stopped", title, ProviderErrors.Text(text, result.RecognitionStopped)));
        }
        else if (result.PagesUnread > result.PagesUnsupported)
        {
            _notes.Add(text.Format("documents.added_pages_unread", title, result.PagesUnread - result.PagesUnsupported));
        }

        if (result.PagesUnsupported > 0)
        {
            _notes.Add(text.Format("documents.pages.unsupported", title, result.PagesUnsupported));
        }

        if (ocrCard.TakeFailureNotice())
        {
            // Once per run: the graphics card failed and the processor read the pages (the reason is in the log).
            _notes.Add(text["documents.ocr.gpu_fallback"]);
        }
    }

    private void Estimate(DocumentImportViewModel row)
    {
        var model = TextModel;
        row.CanExtract = model is not null;
        if (!row.RangeValid)
        {
            row.Estimate = text.Format("documents.import.pages.invalid", row.Probe.Pages);
            row.EstimateIsError = true;
            return;
        }

        var pages = row.PagesChosen;
        var lines = new List<string>
        {
            text.Format("documents.import.reading", pages, EstimateText.Time(text, TimeSpan.FromSeconds(pages * PageSecondsMin), TimeSpan.FromSeconds(pages * PageSecondsMax))),
        };
        if (row.HasImagePages)
        {
            lines.Add(model is null
                ? text["documents.import.extract.none"]
                : row.Extract
                    ? text.Format("documents.import.extract.estimate", row.ImagePages, model.Name,
                        EstimateText.Extraction(text, model, reader.Estimate(model, row.ImagePages, _card ?? 0)))
                    : string.Empty);
        }

        row.Estimate = string.Join("\n", lines.Where(l => l.Length > 0));
        row.EstimateIsError = false;
    }

    private void OnPending(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is DocumentImportViewModel row && e.PropertyName is nameof(DocumentImportViewModel.Range) or nameof(DocumentImportViewModel.Extract))
        {
            Estimate(row);
        }
    }

    private Task AddAddressAsync(DocumentKind kind)
    {
        var address = Address.Trim();
        if (address.Length == 0)
        {
            Say(text["documents.address.empty"], error: true);
            return Task.CompletedTask;
        }

        var language = WikipediaLanguage.Trim();
        return RunAsync([(address, (profile, progress, token) => library.AddWebAsync(profile, kind, address, language, progress, token))], clearAddress: true);
    }

    private async Task RunAsync(IReadOnlyList<(string Name, Func<Guid, IProgress<DocumentProgress>, CancellationToken, Task<DocumentAddResult>> Add)> adds,
        bool clearAddress = false, bool countAdded = true, CancellationToken outer = default)
    {
        if (adds.Count == 0)
        {
            return;
        }

        if (session.Profile is not { } profile)
        {
            Say(text["profile.needed"], error: true);
            session.AskForProfile();
            return;
        }

        if (Busy)
        {
            return;
        }

        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(outer);
        _cancel = cancel;
        Busy = true;
        _notes.Clear();
        var added = 0;
        var failures = new List<string>();
        var notes = new List<string>();
        try
        {
            foreach (var (name, add) in adds)
            {
                try
                {
                    var result = await add(profile.Id, new Progress<DocumentProgress>(Show), cancel.Token).ConfigureAwait(true);
                    added++;
                    if (result.Document.Status == DocumentStatus.NoText)
                    {
                        notes.Add(text.Format("documents.added_no_text", result.Document.Title));
                    }

                    if (result.EmbeddingError.Length > 0)
                    {
                        notes.Add(text.Format("documents.index_failed", result.EmbeddingError));
                    }
                }
                catch (DocumentRejectedException ex)
                {
                    logger.LogWarning("A document was not added ({Code})", ex.Code);
                    failures.Add(name + ": " + Reason(ex));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
                {
                    logger.LogError(ex, "A document could not be added");
                    failures.Add(name + ": " + ex.Message);
                }
                catch (ModelNotReadyException ex)
                {
                    logger.LogWarning("The text extraction model is not ready: {Missing}", ex.MissingName);
                    failures.Add(name + ": " + text["documents.import.extract.none"]);
                }
            }
        }
        catch (OperationCanceledException)
        {
            notes.Add(text["documents.add_canceled"]);
        }
        finally
        {
            _cancel = null;
            Busy = false;
            Progress = string.Empty;
            work.Clear(this);
        }

        notes.AddRange(_notes);
        _notes.Clear();

        if (clearAddress && added > 0)
        {
            Address = string.Empty;
        }

        var line = string.Join("\n", new[] { added > 0 && countAdded ? text.Format("documents.added", added) : string.Empty }.Concat(notes).Concat(failures).Where(l => l.Length > 0));
        Say(line, error: failures.Count > 0);
        await LoadAsync().ConfigureAwait(true);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Show(DocumentProgress progress)
    {
        Progress = progress.Stage switch
        {
            DocumentStage.Embedding when progress.Total > 0 => text.Format("documents.stage.embedding_count", progress.Name, progress.Done, progress.Total),
            DocumentStage.Extracting when progress.Total > 0 => text.Format("documents.stage.extracting_count", progress.Name, Math.Min(progress.Done + 1, progress.Total),
                progress.Total),
            _ => text.Format("documents.stage." + progress.Stage.ToString().ToLowerInvariant(), progress.Name),
        };

        // The activity line shows it too: a 700-page volume takes a while, and the panel may be closed.
        work.Show(this, Progress);
    }

    private void Say(string line, bool error)
    {
        Status = line;
        StatusIsError = error;
        if (line.Length > 0)
        {
            activity.Add(error ? ActivityLevel.Error : ActivityLevel.Info, line);
        }
    }

    private string Info(SourceDocument document)
    {
        var parts = new List<string> { text["documents.kind." + document.Kind.ToString().ToLowerInvariant()] };
        if (document.Pages > 0)
        {
            parts.Add(text.Format("documents.pages", document.Pages));
        }

        parts.Add(text.Format("documents.passages", document.Chunks));
        parts.Add(Megabytes(document.Bytes));
        if (document.Kind == DocumentKind.Wikipedia && document.Language.Length > 0)
        {
            parts.Add(document.Language);
        }

        return string.Join(" · ", parts);
    }

    /// <summary>The problem of a document whose pages are known (0.1.25): only that nothing could be read, or that it was cut; the pages line says the rest.</summary>
    private string NoTextProblem(SourceDocument document) => document.Status == DocumentStatus.NoText
        ? text[document.Kind == DocumentKind.Pdf ? "documents.problem.scan" : "documents.problem.empty"]
        : document.StatusDetail == "cut" ? text["documents.problem.cut"] : string.Empty;

    private string Problem(SourceDocument document) => document.Status == DocumentStatus.NoText
        ? text[document.Kind == DocumentKind.Pdf ? "documents.problem.scan" : "documents.problem.empty"]
        : document.StatusDetail == "cut" ? text["documents.problem.cut"]
        : document.Kind == DocumentKind.Pdf && document.PagesWithoutText > 0 ? text.Format("documents.problem.image_pages", document.PagesWithoutText)
        : string.Empty;

    private static string Megabytes(long bytes) => bytes < 1_000_000
        ? Math.Max(1, (int)Math.Round(bytes / 1000.0)).ToString(CultureInfo.InvariantCulture) + " KB"
        : (bytes / 1_000_000.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";

    private void OnRow(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DocumentRowViewModel.Checked))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Raise()
    {
        OnPropertyChanged(nameof(HasReady));
        OnPropertyChanged(nameof(HasUsable));
        OnPropertyChanged(nameof(Header));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmbedderReady));
        OnPropertyChanged(nameof(SearchLine));
    }
}
