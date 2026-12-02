using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Documents;
using TMConcept.Core.Hardware;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Desktop.Documents;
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
public sealed partial class DocumentLibraryViewModel(ICurrentProfile session, IDocumentLibrary library, IFileDialogs dialogs, IActivityLog activity, IAppText text,
    ILogger<DocumentLibraryViewModel> logger, IVramProbe vram, IWorkStatus work, IPageReadEngines engines, IDocumentLibraryText words, IDocumentRemoval removal,
    IDocumentAddBatch batch, IDocumentImports imports, IMissingPageReads missing, IDocumentIndexing indexing)
    : ViewModelBase
{
    private readonly List<string> _notes = [];
    private CancellationTokenSource? _cancel;
    private Func<StepPickerViewModel?>? _picker;
    private long? _card;

    /// <summary>PDFs picked and waiting for the user's choice of pages and text extraction (0.1.24).</summary>
    public ObservableCollection<DocumentImportViewModel> Pending => imports.Pending;

    /// <summary>Whether a PDF waits to be added.</summary>
    public bool HasPending => imports.HasPending;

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
        var rows = missing.Due(Documents);
        if (rows.Count == 0 || TextModel is not { } model || Busy)
        {
            return !cancellationToken.IsCancellationRequested;
        }

        if (missing.Declined(rows))
        {
            return !cancellationToken.IsCancellationRequested;
        }

        var pages = rows.Sum(r => r.MissingCount);
        if (!await missing.AllowAsync(model, rows, _card ?? 0).ConfigureAwait(true))
        {
            logger.LogInformation("The online reading of {Pages} missing pages before the run was declined", pages);
            Say(text.Format("documents.pages.online.declined", pages), error: false);
            return !cancellationToken.IsCancellationRequested;
        }

        logger.LogInformation("{Documents} documents have {Pages} pages still to read; they are read before the run", rows.Count, pages);
        activity.Add(ActivityLevel.Info, text.Format("documents.pages.reading_before_use", pages, rows.Count));
        await RunAsync(rows.Select(row => (row.Title, (DocumentAdd)((profile, progress, token) => ReadMissingOneAsync(profile, row, progress, token, automatic: true))))
            .ToList(), countAdded: false, outer: cancellationToken).ConfigureAwait(true);
        if (cancellationToken.IsCancellationRequested)
        {
            return false;
        }

        missing.Tried(rows.Select(r => r.Id), Documents);
        return true;
    }

    /// <summary>The model choice of the page (the text extraction step is read from it).</summary>
    public void UsePicker(Func<StepPickerViewModel?> picker)
    {
        _picker = picker;
        imports.Use(() => TextModel, () => _card ?? 0);
    }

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
            var row = new DocumentRowViewModel(document, words.Info(document), words.Problem(document, state.Known))
            {
                Checked = ticked.Contains(document.Id),
                Pages = state,
                PagesLine = words.PagesLine(state),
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

        var failures = await imports.StageAsync(files).ConfigureAwait(true);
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
        imports.Estimate();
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

        await RunAsync([(row.Title, (DocumentAdd)((profile, progress, token) => ReadMissingOneAsync(profile, row, progress, token, automatic: false)))], countAdded: false).ConfigureAwait(true);
        missing.Tried([row.Id], Documents);
    }

    /// <summary>Adds the waiting PDFs as chosen (a page range that is not one of its file stops it with the reason).</summary>
    [RelayCommand]
    public Task AddPendingAsync()
    {
        if (imports.RangeProblem() is { } wrong)
        {
            Say(wrong, error: true);
            return Task.CompletedTask;
        }

        var rows = imports.Take();
        OnPropertyChanged(nameof(HasPending));
        return RunAsync(rows.Select(row => (row.Name, (DocumentAdd)((profile, progress, token) => AddPendingAsync(profile, row, progress, token)))).ToList());
    }

    /// <summary>Lets go of the waiting PDFs.</summary>
    [RelayCommand]
    public void DiscardPending()
    {
        imports.Take();
        OnPropertyChanged(nameof(HasPending));
    }

    /// <summary>Lets go of one waiting PDF.</summary>
    [RelayCommand]
    public void RemovePending(DocumentImportViewModel? row)
    {
        imports.Remove(row);
        OnPropertyChanged(nameof(HasPending));
    }

    /// <summary>Adds <paramref name="files"/> one after the other; each one's failure is told and the others go on.</summary>
    public Task AddFilesAsync(IReadOnlyList<string> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        return RunAsync(files.Select(f => (Path.GetFileName(f), (DocumentAdd)((profile, progress, token) => library.AddFileAsync(profile, f, progress, token)))).ToList());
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

        if (await removal.DeleteAsync(row, session.Profile?.Name ?? string.Empty).ConfigureAwait(true) is not { } outcome)
        {
            return;
        }

        Say(outcome.Line, outcome.Error);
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

        var reason = await removal.RemoveAsync(ids, profile).ConfigureAwait(true);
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

        var (ready, reason) = await indexing.InstallAsync().ConfigureAwait(true);
        OnPropertyChanged(nameof(EmbedderReady));
        OnPropertyChanged(nameof(SearchLine));
        if (!ready)
        {
            if (reason.Length > 0)
            {
                Say(reason, error: true);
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
            var (line, error) = await indexing.IndexAsync(new Progress<DocumentProgress>(Show), cancel.Token).ConfigureAwait(true);
            Say(line, error);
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

    /// <summary>The engine of "Text from scanned pages": the chosen one, or the local OCR when none is chosen (0.1.27).</summary>
    private CatalogModel? TextModel => engines.TextModel(_picker?.Invoke());

    /// <summary>
    /// Reads the missing pages of one document with the chosen engine (its run ended with the outcome, like an add). A declined engine install
    /// of the read before a run (<paramref name="automatic"/>) is remembered for the app run; one that is made ready forgets it.
    /// </summary>
    private async Task<DocumentAddResult> ReadMissingOneAsync(Guid profile, DocumentRowViewModel row, IProgress<DocumentProgress> progress, CancellationToken token,
        bool automatic)
    {
        var engine = await engines.StartAsync(_picker?.Invoke(), profile, row.Title, row.MissingCount, _notes, token).ConfigureAwait(true);
        missing.EngineReady(engine is not null, automatic);
        if (engine is null)
        {
            throw new OperationCanceledException();
        }

        return await engines.RunAsync(engine, () => library.ReadMissingAsync(row.Document, new DocumentReadOptions(null, engine.Recognizer), progress, token),
            async result =>
            {
                _notes.AddRange(words.Notes(result, engine));
                var state = (await library.PageStatesAsync(profile, [result.Document], CancellationToken.None).ConfigureAwait(true))[result.Document.Id];
                _notes.Add(text.Format("documents.pages.done", result.Document.Title, state.Ready, state.Pages));
            }).ConfigureAwait(true);
    }

    /// <summary>Each document row's button and estimate for its missing pages, with the engine chosen now.</summary>
    private void RefreshRows()
    {
        var model = TextModel;
        foreach (var row in Documents.Where(r => r.HasMissing))
        {
            words.Estimate(row, model, _card ?? 0);
        }
    }

    /// <summary>
    /// Adds one waiting PDF: its page range, and, when its image pages are to be read, the text extraction model made ready (a local one is
    /// installed after its question) and its run started; the run is ended with the add's outcome, so its cost is counted whatever happens.
    /// </summary>
    private async Task<DocumentAddResult> AddPendingAsync(Guid profile, DocumentImportViewModel row, IProgress<DocumentProgress> progress, CancellationToken token)
    {
        var engine = row.Extract && row.HasImagePages
            ? await engines.StartAsync(_picker?.Invoke(), profile, row.Name, row.ImagePages, _notes, token).ConfigureAwait(true)
            : null;
        return await engines.RunAsync(engine, () => library.AddFileAsync(profile, row.File, new DocumentReadOptions(row.Pages, engine?.Recognizer), progress, token),
            result =>
            {
                _notes.AddRange(words.Notes(result, engine));
                return Task.CompletedTask;
            }).ConfigureAwait(true);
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

    private async Task RunAsync(IReadOnlyList<(string Name, DocumentAdd Add)> adds,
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
        (int Added, string Line, bool Failed) outcome;
        try
        {
            // The adds' own notes (pages read and by what) are written into _notes while they run and go into the line after the batch's.
            outcome = await batch.RunAsync(adds, profile.Id, new Progress<DocumentProgress>(Show), _notes, countAdded, cancel.Token).ConfigureAwait(true);
        }
        finally
        {
            _cancel = null;
            Busy = false;
            Progress = string.Empty;
            work.Clear(this);
        }

        _notes.Clear();
        if (clearAddress && outcome.Added > 0)
        {
            Address = string.Empty;
        }

        Say(outcome.Line, error: outcome.Failed);
        await LoadAsync().ConfigureAwait(true);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Show(DocumentProgress progress)
    {
        Progress = words.Progress(progress);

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
