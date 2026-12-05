using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Endpoints;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Profiles;
using TMConcept.Core.Speech;
using TMConcept.Core.Tools;
using TMConcept.Desktop.Collections;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Pickers;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The model pickers of one page (Generate concepts, Concept → video, Profile): only the steps that page uses, shown with the selected
/// profile's last choices of one direction (plan 0.1.92, <see cref="ChoiceScope"/>; a new profile or direction starts with nothing paid
/// chosen, the other direction's are copied only by "Öbür yöndekileri kopyala"; the "Recommended" chips stay). There is no Save button: every
/// change the user makes is saved for the profile at once (0.1.17, the developer: a choice stays exactly as the user last chose it, also
/// after a page switch, a restart, a new key or a new server). A saved model that is not offered now (its server gone, a model removed) is
/// never replaced on its own: it is shown as unavailable with the reason and kept. Before the page starts a process,
/// <see cref="PrepareAsync"/> makes the choices ready — licenses (Remotion, Supertonic) are asked, a provider without an API key is offered
/// a key right there (tested; only a working key is kept), then ONE confirmation lists every download and the install runs with progress.
/// Anything declined, missing, unavailable or failed stops the process before anything is paid for, with the reason on the page and in the log.
/// <para>0.1.88 (big classes 1): the picker only runs the cards; a card is built by <see cref="IStepRowFactory"/> (its entries by
/// <see cref="IStepOptionFactory"/>), its saved choice found by <see cref="ISavedChoiceMatcher"/> and written by <see cref="IStepChoiceCodec"/>,
/// its note by <see cref="IStepNoteWriter"/>, its voices by <see cref="IStepVoiceList"/>, the checks before a process by
/// <see cref="IStepReadiness"/> (licences and keys through <see cref="IModelStartGate"/>), the bar's line by <see cref="IStepSummary"/>; a load
/// updates the cards shown in place (B6c, <see cref="IStepRowSync"/>).</para>
/// </summary>
public sealed partial class StepPickerViewModel(IModelCatalog catalog, IStepModelStore steps, IVoiceSampleLibrary voiceSamples, IComponentInstallFlow installs,
    IModelStartGate gate, Catalog.IHardwareSnapshotProvider hardware, IAppText text, ILogger<StepPickerViewModel> logger, ILocalServerSync localServers,
    IAccountVoiceLibrary accountVoices, IStepRowFactory rowFactory, IStepChoiceCodec codec, IStepNoteWriter notes,
    IStepVoiceList voices, IStepReadiness readiness, IStepRequirements requirements, IStepSummary summary, IStepRowSync rowSync,
    IVoiceSampleSpeaker speaker, ISpeechService speech, IStepModelCopy copies) : ViewModelBase, IStepModelPicker
{
    // Never disposed (both): without AvailableWaitHandle they hold nothing unmanaged (a picker lives as long as its page).
    private readonly SemaphoreSlim _saving = new(1, 1);
    private readonly SemaphoreSlim _loading = new(1, 1);
    private IReadOnlyList<string> _steps = [];
    private ChoiceScope? _scope;
    private string _language = ContentLanguages.English;
    private bool _languageFollowed;

    // Set while the cards take a load's content or a row's voices are listed again after an account read: those changes are not the user's
    // choice and save nothing.
    private bool _refilling;

    // What the last load saw of this computer, for the fit of every entry (S3, B9).
    private Catalog.HardwareSnapshot _hardware = new();

    /// <summary>Raised when a choice changes (the page updates its estimate).</summary>
    public event EventHandler? Changed;

    /// <summary>The steps of the page, one card each.</summary>
    public ObservableCollection<StepModelRowViewModel> Rows { get; } = [];

    /// <summary>
    /// The choices on one line for the folded models bar (0.1.13, the developer: the pickers "take needless room"): "Code: Claude Sonnet
    /// 5.5 (medium) · Engine: HyperFrames · Images: off · Voice: Kokoro af_heart". Read in the current language.
    /// </summary>
    public string Summary => summary.Of(Rows);

    /// <summary>The profile and direction whose choices are shown.</summary>
    public ChoiceScope? Scope => _scope;

    /// <summary>Preparing (keys, installs) or saving: the pickers are locked.</summary>
    [ObservableProperty]
    public partial bool Busy { get; set; }

    /// <summary>Install progress 0–100.</summary>
    [ObservableProperty]
    public partial double Percent { get; set; }

    /// <summary>What is being installed.</summary>
    [ObservableProperty]
    public partial string Progress { get; set; } = string.Empty;

    /// <summary>Why the last <see cref="PrepareAsync"/> did not start the process (empty when it did).</summary>
    [ObservableProperty]
    public partial string Status { get; set; } = string.Empty;

    /// <summary>A sample is being spoken.</summary>
    [ObservableProperty]
    public partial bool Listening { get; set; }

    /// <summary>
    /// How many step cards stand side by side (1 = a column). The video page shows its three steps side by side so the whole area fits
    /// without scrolling (two columns left the lists below too little room at 820 px).
    /// </summary>
    [ObservableProperty]
    public partial int Columns { get; set; } = 1;

    /// <summary>
    /// Compact cards: a note shows at most <see cref="CompactNoteLines"/> lines (the whole note is its tooltip). The purpose of a step is
    /// always the "?" next to its title, never a line under it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoteLines))]
    public partial bool Compact { get; set; }

    /// <summary>Lines of a note on a compact card.</summary>
    public const int CompactNoteLines = 3;

    /// <summary>Most lines of a note (0 = all).</summary>
    public int NoteLines => Compact ? CompactNoteLines : 0;

    /// <summary>
    /// The look for the user's own Ollama and LM Studio that the last <see cref="LoadAsync"/> started in the background, with the rows
    /// loaded again when it added a server (tests wait for it); a finished task when nothing runs.
    /// </summary>
    public Task LocalServersLooked { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Shows the steps <paramref name="stepCodes"/> in the page's order with the saved choices of <paramref name="scope"/>, voices of
    /// <paramref name="language"/>. The look for the user's own Ollama or LM Studio (up to 1.5 s per address when none answers) is not
    /// waited for (0.1.40): the rows show the known models at once and a server found meanwhile is added to them when the look ends
    /// (<see cref="LocalServersLooked"/>).
    /// </summary>
    public async Task LoadAsync(ChoiceScope? scope, string language, IReadOnlyList<string> stepCodes)
    {
        ArgumentNullException.ThrowIfNull(stepCodes);
        await LoadRowsAsync(scope, language, stepCodes).ConfigureAwait(true);
        LocalServersLooked = LookForLocalServersAsync();
    }

    /// <summary>
    /// The user's own Ollama or LM Studio, not added by hand yet, is added with its models (at most once a minute) off the window's
    /// thread; when one was added the rows are loaded again with the steps and the profile shown now (not while preparing a process).
    /// </summary>
    private async Task LookForLocalServersAsync()
    {
        int added;
        try
        {
            added = await Task.Run(() => localServers.SyncAsync(force: false, CancellationToken.None)).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            logger.LogWarning(ex, "Looking for Ollama and LM Studio on this computer failed; the pickers list the saved servers only");
            return;
        }

        if (added == 0 || Busy || _steps.Count == 0)
        {
            return;
        }

        try
        {
            // The profile, language and steps are read after the wait (null): a load for another profile that ran meanwhile wins.
            await LoadRowsAsync(null, string.Empty, null).ConfigureAwait(true);

            // The page reads its estimate again (the rows are new).
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            logger.LogWarning(ex, "The pickers could not be loaded again with the local server that was found");
        }
    }

    /// <summary>
    /// Builds the rows; <paramref name="stepCodes"/> null (the reload after a found server) takes the profile, language and steps the
    /// last load showed, read only once it is its turn, so it never brings back a profile that a load before it replaced.
    /// </summary>
    private async Task LoadRowsAsync(ChoiceScope? scope, string language, IReadOnlyList<string>? stepCodes)
    {
        // A load and the reload after a found server never build the rows at the same time.
        await _loading.WaitAsync().ConfigureAwait(true);
        try
        {
            if (stepCodes is null)
            {
                await LoadRowsOnceAsync(_scope, _language, _steps).ConfigureAwait(true);
            }
            else
            {
                await LoadRowsOnceAsync(scope, language, stepCodes).ConfigureAwait(true);
            }
        }
        finally
        {
            _loading.Release();
        }
    }

    private async Task LoadRowsOnceAsync(ChoiceScope? scope, string language, IReadOnlyList<string> stepCodes)
    {
        _scope = scope;
        _language = language;
        _steps = stepCodes;

        // A Node.js on the PATH counts as installed only once it was looked at (once per run): before any note says "not installed".
        await installs.Planner.RefreshAllAsync(CancellationToken.None).ConfigureAwait(true);

        // The user's own voices (a voice that copies a voice lists them): added or removed on the settings page meanwhile.
        await voiceSamples.RefreshAsync(CancellationToken.None).ConfigureAwait(true);

        // The account voices last read (ElevenLabs, 0.1.47): before the rows, so a saved account voice is found; the account is read
        // again after the rows are shown (RefreshAccountVoicesAsync), never waited for here.
        await accountVoices.LoadAsync(CancellationToken.None).ConfigureAwait(true);
        var saved = scope is { } shown ? await steps.ListAsync(shown, CancellationToken.None).ConfigureAwait(true) : [];

        // The image build chosen now and the graphics cards, read once for every picker (0.1.80, B6b; off the UI thread): the image build
        // for the colour of each local image model, the cards for the voices and for whether each model of the app's Ollama fits.
        _hardware = (await hardware.GetAsync().ConfigureAwait(true)).For(stepCodes.Contains(PipelineSteps.Images), stepCodes.Contains(PipelineSteps.Speech),
            catalog.All.Any(m => m.Origin == ModelOrigin.AppOllama));
        if (!_languageFollowed)
        {
            // The summary is read in the interface language: a language switch tells the bar to read it again.
            _languageFollowed = true;
            text.LanguageChanged += (_, _) => OnPropertyChanged(nameof(Summary));
        }

        Status = string.Empty;
        var fresh = stepCodes.Select(c => PipelineSteps.All.FirstOrDefault(s => s.Code == c)).OfType<PipelineStep>()
            .Select(step => rowFactory.Create(step, saved.FirstOrDefault(s => s.Step == step.Code), _language, _hardware)).ToList();
        Show(fresh);
        foreach (var row in Rows)
        {
            await notes.WriteAsync(row).ConfigureAwait(true);
        }

        OnPropertyChanged(nameof(Summary));
        _ = RefreshAccountVoicesAsync(force: false);
    }

    /// <summary>
    /// Puts the fresh cards on the page (B6c, 0.1.88): a card of the same step already shown takes the fresh one's content in place (its
    /// lists change only where they differ, so the pickers are not redrawn); a new step gets the fresh card, a step no longer shown leaves.
    /// </summary>
    private void Show(IReadOnlyList<StepModelRowViewModel> fresh)
    {
        _refilling = true;
        try
        {
            var shown = Rows.ToDictionary(r => r.Step.Code, StringComparer.Ordinal);
            var wanted = fresh.Select(f => shown.TryGetValue(f.Step.Code, out var old) && rowSync.CanKeep(old, f) ? rowSync.Apply(old, f) : f).ToList();
            foreach (var gone in Rows.Where(r => !wanted.Contains(r)))
            {
                gone.PropertyChanged -= OnRowChanged;
            }

            foreach (var added in wanted.Where(r => !Rows.Contains(r)))
            {
                added.PropertyChanged += OnRowChanged;
            }

            CollectionSync.Apply(Rows, wanted);
        }
        finally
        {
            _refilling = false;
        }
    }

    /// <summary>
    /// Reads the account voices of the narration's online model again (ElevenLabs) and lists them on the row; without
    /// <paramref name="force"/> only when the last read is older than <see cref="AccountVoiceLibrary.RefreshEvery"/>. The window never
    /// waits: the list shown stays until the answer, a failure leaves the fixed voices (and the last saved list) with a warning.
    /// </summary>
    private async Task RefreshAccountVoicesAsync(bool force, StepModelRowViewModel? only = null)
    {
        foreach (var row in Rows.Where(r => r.CanRefreshVoices && (only is null || r == only)).ToList())
        {
            if (row.Selected?.Model is not { } model || !voices.Due(model, force))
            {
                continue;
            }

            row.VoicesBusy = true;
            try
            {
                if (await voices.ReadAccountAsync(row, model).ConfigureAwait(true) && Rows.Contains(row) && row.Selected?.Model == model)
                {
                    RefillVoices(row);
                }
            }
            finally
            {
                row.VoicesBusy = false;
            }
        }
    }

    /// <summary>"Öbür yöndekileri kopyala" (plan 0.1.92): only the shown direction's steps without a choice take the other direction's
    /// (<see cref="IStepModelCopy"/>), then the cards show them and the page follows as after a choice.</summary>
    [RelayCommand]
    public async Task CopyOtherDirectionAsync()
    {
        if (_scope is { } scope && !Busy && await copies.CopyMissingAsync(scope, CancellationToken.None).ConfigureAwait(true) > 0)
        {
            await LoadRowsAsync(null, string.Empty, null).ConfigureAwait(true);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>"Refresh voices" of a row: reads the account again now.</summary>
    [RelayCommand]
    public async Task RefreshVoicesAsync(StepModelRowViewModel? row)
    {
        if (row is not null && !row.VoicesBusy)
        {
            await RefreshAccountVoicesAsync(force: true, row).ConfigureAwait(true);
        }
    }

    /// <summary>Lists the voices of a row again, the chosen one kept (<see cref="IStepVoiceList.Refill"/>; not the user's change).</summary>
    private void RefillVoices(StepModelRowViewModel row)
    {
        _refilling = true;
        try
        {
            voices.Refill(row, _language);
        }
        finally
        {
            _refilling = false;
        }
    }

    /// <summary>The row of a step (null when the page does not show it).</summary>
    public StepModelRowViewModel? Row(string step) => Rows.FirstOrDefault(r => r.Step.Code == step);

    /// <summary>The model chosen for a step now (null = none / off).</summary>
    public CatalogModel? Model(string step) => Row(step)?.Selected?.Model;

    /// <summary>The choice a row shows now, as it would be saved (null = nothing chosen for a required step).</summary>
    public StepModelChoice? Choice(string step) => Row(step) is { } row ? codec.Desired(row, _scope) : null;

    /// <summary>
    /// Makes the choices of <paramref name="needed"/> ready for a process and saves every row of the page for the profile. A required step
    /// without a model, a declined license, a provider without a working key (the user can add one in the dialog), a declined or failed
    /// install: false, with the reason in <see cref="Status"/> and the log; nothing was started or paid for. <paramref name="purposeKey"/>
    /// names what waits in the download confirmation; <paramref name="components"/> are installed in the same confirmation (ffmpeg for a video).
    /// <paramref name="models"/> are the models the page's other choices need (the profile's music model, the video page's sections, S3: they
    /// were a branch of their own on the page): their licences and an online model's key are asked after the rows', their downloads go into
    /// the same one confirmation.
    /// </summary>
    public async Task<bool> PrepareAsync(IReadOnlyList<string> needed, string purposeKey, CancellationToken cancellationToken,
        IReadOnlyList<string>? components = null, IReadOnlyList<CatalogModel>? models = null)
    {
        ArgumentNullException.ThrowIfNull(needed);
        if (Busy)
        {
            // Never an empty reason: the caller shows Status in red.
            Status = text["picker.busy"];
            return false;
        }

        if (_scope is null)
        {
            Status = text["picker.no_profile"];
            return false;
        }

        Busy = true;
        Status = string.Empty;
        try
        {
            var rows = Rows.Where(r => needed.Contains(r.Step.Code)).ToList();
            if (readiness.Refusal(rows, _hardware) is { } refusal)
            {
                Status = refusal;
                return false;
            }

            if ((await readiness.LicensesAsync(rows).ConfigureAwait(true) ?? await readiness.KeysAsync(rows, cancellationToken).ConfigureAwait(true)) is { } refused)
            {
                Status = refused;
                return false;
            }

            if (models is { Count: > 0 } && await gate.AllowAsync(models, cancellationToken).ConfigureAwait(true) is { Ready: false } allowed)
            {
                logger.LogWarning("Process not started: a model of the page's other choices is not allowed ({Reason})", allowed.Reason);
                Status = allowed.Reason;
                return false;
            }

            var codes = (components ?? []).Concat(rows.SelectMany(requirements.Of)).Concat((models ?? []).SelectMany(m => m.Requires))
                .Distinct(StringComparer.Ordinal).ToList();
            if (codes.Count > 0)
            {
                Percent = 0;
                var outcome = await gate.InstallAsync(codes, purposeKey, InstallProgress(), cancellationToken).ConfigureAwait(true);
                Progress = string.Empty;
                foreach (var row in rows)
                {
                    await notes.WriteAsync(row).ConfigureAwait(true);
                }

                if (!outcome.Ready)
                {
                    logger.LogWarning("Process not started: what the chosen models need is not installed");
                    Status = outcome.Reason;
                    return false;
                }
            }

            await SaveRowsAsync(rows).ConfigureAwait(true);
            return true;
        }
        finally
        {
            Progress = string.Empty;
            Busy = false;
        }
    }

    /// <summary>Saves the rows that changed since they were loaded or last saved (the profile's last choices).</summary>
    public Task SaveAsync() => SaveRowsAsync(Rows.ToList());

    /// <summary>Saves those of <paramref name="rows"/> that changed since they were loaded or last saved.</summary>
    private async Task SaveRowsAsync(IReadOnlyList<StepModelRowViewModel> rows)
    {
        if (_scope is not { } scope)
        {
            return;
        }

        // One save at a time: quick clicks on the speed's arrows start a save each, and an older one finishing last must not win.
        await _saving.WaitAsync().ConfigureAwait(true);
        try
        {
            foreach (var row in rows.Where(r => codec.Key(r) != r.Saved))
            {
                // The key of what is written now: a change made while it is written (the database works in the background since 0.1.39)
                // differs from it, so the next save writes that change too instead of taking it as saved.
                var key = codec.Key(row);
                if (codec.Desired(row, scope) is { } choice)
                {
                    await steps.SaveAsync(choice, CancellationToken.None).ConfigureAwait(true);
                }
                else
                {
                    await steps.ClearAsync(row.Step.Code, scope, CancellationToken.None).ConfigureAwait(true);
                }

                row.Saved = key;
                logger.LogInformation("Profile choice saved: step {Step} uses {Model}", row.Step.Code, codec.Describe(row));
            }
        }
        finally
        {
            _saving.Release();
        }
    }

    /// <summary>Speaks a sample sentence with the row's voice and opens it (an online voice is paid; a local one is installed first, after asking).</summary>
    [RelayCommand]
    public async Task ListenAsync(StepModelRowViewModel? row)
    {
        if (row?.Selected?.Model is not { } model || Listening || Busy)
        {
            return;
        }

        Listening = true;
        try
        {
            // The same way as a process: the voice's terms, a key for an online voice, one confirmation listing the downloads.
            if ((speech.EngineOf(model) is { IsLocal: true, Ready: false } || model.Origin != ModelOrigin.Local)
                && !await PrepareRowAsync(row, "install.purpose.listen").ConfigureAwait(true))
            {
                return;
            }

            await speaker.SpeakAsync(codec.Desired(row, _scope) ?? new StepModelChoice(), _language).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is SpeechException or IOException or UnauthorizedAccessException or Core.Providers.ProviderException)
        {
            logger.LogWarning(ex, "Listen failed");
            row.Note = text.Format("speech.failed", ex.Message);
            row.NoteIsWarning = true;
        }
        finally
        {
            Listening = false;
        }
    }

    private async Task<bool> PrepareRowAsync(StepModelRowViewModel row, string purposeKey)
    {
        if (await readiness.LicensesAsync([row]).ConfigureAwait(true) is not null)
        {
            return false;
        }

        Busy = true;
        try
        {
            if (await readiness.KeysAsync([row], CancellationToken.None).ConfigureAwait(true) is { } noKey)
            {
                Status = noKey;
                row.Note = noKey;
                row.NoteIsWarning = true;
                return false;
            }

            Percent = 0;
            var outcome = await gate.InstallAsync(requirements.Of(row), purposeKey, InstallProgress(), CancellationToken.None).ConfigureAwait(true);
            if (!outcome.Ready)
            {
                logger.LogInformation("Listen not started: the local voice is not installed");
                row.Note = outcome.Reason;
                row.NoteIsWarning = true;
                return false;
            }
        }
        finally
        {
            Progress = string.Empty;
            Busy = false;
        }

        await notes.WriteAsync(row).ConfigureAwait(true);
        return true;
    }

    private async void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_refilling)
        {
            return;
        }

        if (sender is not StepModelRowViewModel row || e.PropertyName is not (nameof(StepModelRowViewModel.Selected) or nameof(StepModelRowViewModel.Engine)
            or nameof(StepModelRowViewModel.Effort) or nameof(StepModelRowViewModel.Voice) or nameof(StepModelRowViewModel.Speed)))
        {
            return;
        }

        if (row.Selected is null || (e.PropertyName == nameof(StepModelRowViewModel.Effort) && row.Effort is null && row.HasEfforts))
        {
            // A picker whose list is being replaced pushes null for a moment: not a choice, nothing is saved or shown.
            return;
        }

        try
        {
            if (e.PropertyName is nameof(StepModelRowViewModel.Selected) or nameof(StepModelRowViewModel.Voice) && row.Fallback.Length > 0)
            {
                // The user chose: the note about the replaced choice is not true any more.
                row.Fallback = string.Empty;
            }

            if (e.PropertyName == nameof(StepModelRowViewModel.Selected))
            {
                voices.Fill(row, row.Voice?.Value ?? string.Empty, _language);
                row.VoiceStatus = string.Empty;
                _ = RefreshAccountVoicesAsync(force: false, row);
            }

            if (e.PropertyName == nameof(StepModelRowViewModel.Selected) && row.Selected.Kind != StepOptionKind.Unavailable && row.Unavailable.Length > 0)
            {
                // The user picked another entry: the unavailable one leaves the list.
                row.Unavailable = string.Empty;
                if (row.Options.FirstOrDefault(o => o.Kind == StepOptionKind.Unavailable) is { } gone)
                {
                    row.Options.Remove(gone);
                }
            }

            OnPropertyChanged(nameof(Summary));
            Changed?.Invoke(this, EventArgs.Empty);

            // Saved at once (0.1.17): the next page switch, restart, key or server never brings an older choice back. The save starts first
            // and runs while the note is written (it runs off the window's thread since 0.1.39 and would delay the note); a note that
            // fails never leaves the choice unsaved.
            var save = SaveRowsAsync([row]);
            try
            {
                if (e.PropertyName is not (nameof(StepModelRowViewModel.Effort) or nameof(StepModelRowViewModel.Speed)))
                {
                    await notes.WriteAsync(row).ConfigureAwait(true);
                }
            }
            finally
            {
                await save.ConfigureAwait(true);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "The choice of the step {Step} could not be noted or saved", row.Step.Code);
        }
    }

    private Progress<ToolProgress> InstallProgress() => new(p =>
    {
        Percent = Math.Round(p.Share * 100);
        Progress = p.Text;
    });
}
