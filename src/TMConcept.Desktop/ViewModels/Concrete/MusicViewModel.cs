using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Components;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Tools;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Music;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The "Müzik üret" page (0.1.54, next to Konseptler and Konseptten video): background music made from the user's own words ("Mısır'ın
/// gizemi" → antik Mısır müziği, "antik Mısır'da disko" → diskoyla karışık; the prompt is free) and, when wanted, the tempo of a reference
/// sound, with the music models the videos use (local and online, with their prices). "Üret" works like every other page (0.1.55; 0.1.54 had
/// its own "download first" button): the chosen model is used when it is installed; otherwise its licence (when not plainly commercial), an
/// online model's key and ONE confirmation listing its downloads (with ffmpeg, which levels every piece: music 5) are asked, then it is installed and the
/// piece is made (<see cref="IModelStartGate"/>). Each piece goes into "Müziklerim", which also takes the user's own audio files; the video
/// page's music choice picks from it. Making a piece is page work (the profile cannot be switched meanwhile, closing asks); Cancel stops it.
/// Choosing a model per video in a batch is not offered (the developer: not now). While the piece is made, its bar (0.1.61,
/// <see cref="Piece"/>) fills with a local model's stage and count, or moves with the time so far for a model that counts nothing.
/// S3 (28 Nov 2026, B8): the model choice is the component the video page's music choice uses too (<see cref="MusicGenerateViewModel"/>).
/// No default model (0.1.65, K12): the page opens with the model chosen last time (<see cref="Core.Settings.AppSettings.MusicPageModel"/>);
/// the first time nothing is chosen and "Üret" waits for the user's choice.
/// Music 1 (2 Dec 2026): under the model choice the chosen model's own settings (<see cref="Settings"/>, built from its declarations, saved per
/// model when a piece is made or another model is chosen), its language note and what it makes of the asked length; a length longer than
/// the model makes at once is made in pieces joined by a cross-fade (music 5: ffmpeg is asked for with every piece, it levels it). What the
/// model can do (its words, its length) is read from the panel's model contract only (<see cref="MusicSettingsViewModel.Model"/>), never from
/// the catalog's flags (review of music 1), and written words count in the estimate and the length note (sung once: one piece).
/// Music 2 (3 Dec 2026): the prompt is the shared music prompt form (<see cref="Composer"/>: the prompt, the negative prompt of a model that
/// takes one, the details, "Sözlü" with the words and their tags, the prompt exactly as it is sent, "İngilizceye çevir"); the page keeps its
/// last form (<see cref="IMusicFormStore"/>, written when a piece is made) and offers the reference sound only for a model that reads a tempo.
/// Music 5 (3 Dec 2026): every piece is levelled by ffmpeg (so ffmpeg is made ready with the model), and each row of Müziklerim has its own
/// choice of sound cleaner and "Sesi temizle" next to "Dinle" and "Sil" (<see cref="CleanAsync"/>: a cleaned copy, the original stays).
/// Music 3 (3 Dec 2026): a row's name can be changed, a piece a video made opens its video, and a piece edited outside the app is put back in
/// its place (the row's commands, <see cref="IMyMusicEditor"/>; this page is the rows' host).
/// </summary>
public sealed partial class MusicViewModel : PageViewModelBase, IMyMusicRowHost
{
    private readonly IFilePicker _files;
    private readonly IMusicMaker _maker;
    private readonly IMyMusic _myMusic;
    private readonly IModelStartGate _gate;
    private readonly IMusicChoiceText _labels;
    private readonly IActivityLog _activity;
    private readonly IConfirmDialog _confirm;
    private readonly Os.IShellLauncher _shell;
    private readonly IAppText _text;
    private readonly Startup.ISettingsAccess _session;
    private readonly IMusicFormStore _forms;
    private readonly IMusicCleaning _cleaning;
    private readonly IMyMusicEditor _editor;
    private readonly ILogger<MusicViewModel> _logger;
    private CancellationTokenSource? _work;
    private bool _formLoaded;

    /// <summary>Creates the page (its model choice from <paramref name="forms"/>; <see cref="ActivateAsync"/> fills it).</summary>
    public MusicViewModel(IMusicFormFactory forms, IFilePicker files, IMusicMaker maker, IMyMusic myMusic, IModelStartGate gate, IMusicChoiceText labels,
        IMusicProgressText progressText, IActivityLog activity, IConfirmDialog confirm, Os.IShellLauncher shell, IAppText text, Startup.ISettingsAccess session,
        IMusicFormStore formStore, IMusicCleaning cleaning, IMyMusicEditor editor, ILogger<MusicViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(forms);
        ArgumentNullException.ThrowIfNull(session);
        _session = session;
        _files = files;
        _maker = maker;
        _myMusic = myMusic;
        _gate = gate;
        _labels = labels;
        _activity = activity;
        _confirm = confirm;
        _shell = shell;
        _text = text;
        _forms = formStore;
        _cleaning = cleaning;
        _editor = editor;
        _logger = logger;
        Piece = new MusicProgressViewModel(progressText);
        Generate = forms.Generate();
        Settings = forms.Settings();
        Composer = forms.Composer();
        Composer.Changed += (_, _) =>
        {
            // What is sent changed: whether it sings decides the plan, the estimate and the length note (and the length in the prompt).
            OnPropertyChanged(nameof(EstimateText));
            OnPropertyChanged(nameof(TakesReference));
            GenerateCommand.NotifyCanExecuteChanged();
            Settings.SetSeconds(AskedSeconds, Sung);
            PlanLength();
        };
        Generate.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MusicGenerateViewModel.Model))
            {
                OnPropertyChanged(nameof(EstimateText));
                GenerateCommand.NotifyCanExecuteChanged();
                SettingsLoading = ShowSettingsAsync(SettingsLoading);
            }
        };
        Generate.Chosen += (_, _) => _ = RememberModelAsync();
        Settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MusicSettingsViewModel.Model))
            {
                // The panel now shows the chosen model: the form shows its fields, whether it sings and what it is sent.
                Composer.Show(Settings.Model);
                Composer.ReferenceTempo = UsesReference;
                OnPropertyChanged(nameof(UsesReference));
                OnPropertyChanged(nameof(EstimateText));
            }
        };
    }

    /// <inheritdoc />
    public override string TitleKey => "nav.music";

    /// <inheritdoc />
    public override int Order => 25;

    /// <summary>The piece's name in "Müziklerim" (empty = the prompt's first words).</summary>
    [ObservableProperty]
    public partial string PieceTitle { get; set; } = string.Empty;

    /// <summary>The length asked for (seconds; a model with a fixed length ignores it).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstimateText))]
    public partial decimal? Seconds { get; set; } = MusicGenerationRules.DefaultSeconds;

    /// <summary>The shortest length offered (seconds).</summary>
    public int MinSeconds => MusicGenerationRules.MinSeconds;

    /// <summary>The longest length offered (seconds).</summary>
    public int MaxSeconds => MusicGenerationRules.MaxSeconds;

    /// <summary>The music prompt form (music 2; the component the video page's music section uses too).</summary>
    public MusicComposerViewModel Composer { get; }

    /// <summary>The reference sound (full path; empty = none).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReferenceName), nameof(HasReference), nameof(UsesReference))]
    public partial string ReferenceFile { get; set; } = string.Empty;

    /// <summary>The reference sound's name, or "none".</summary>
    public string ReferenceName => ReferenceFile.Length > 0 ? Path.GetFileName(ReferenceFile) : _text["music.reference.none"];

    /// <summary>A reference sound is chosen.</summary>
    public bool HasReference => ReferenceFile.Length > 0;

    /// <summary>The chosen model reads a tempo, so a reference sound is offered (music 2: a field the model does not read is not shown).</summary>
    public bool TakesReference => Composer.TakesTempo;

    /// <summary>The reference sound is measured and its tempo asked for (chosen, and the model reads a tempo).</summary>
    public bool UsesReference => HasReference && TakesReference;

    /// <summary>
    /// The music models (the local ones with their install state, the online ones with their prices) and the chosen one with its yellow note on
    /// this computer: the component the video page's music choice uses too.
    /// </summary>
    public MusicGenerateViewModel Generate { get; }

    /// <summary>
    /// The chosen model's settings, its language note and what it makes of the asked length (music 1): built from the model's declarations only.
    /// </summary>
    public MusicSettingsViewModel Settings { get; }

    /// <summary>The settings panel's last fill (a model chosen; "Üret" waits for it, so a piece never takes a half-filled panel's values).</summary>
    public Task SettingsLoading { get; private set; } = Task.CompletedTask;

    /// <summary>"About 0.08 $ for 120 s" (the local model: free).</summary>
    public string EstimateText
    {
        get
        {
            if (Generate.Model is not { } choice)
            {
                return string.Empty;
            }

            var estimate = _maker.Estimate(choice.Model, AskedSeconds, Sung);
            var line = estimate.Usd == 0 ? _text.Format("music.estimate.free", estimate.Seconds) : _text.Format("music.estimate", _text.Usd(estimate.Usd), estimate.Seconds);
            return estimate.Pieces > 1 ? line + " · " + _text.Format("music.estimate.pieces", estimate.Pieces) : line;
        }
    }

    /// <summary>A piece is being made (Cancel is shown).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Idle))]
    [NotifyCanExecuteChangedFor(nameof(GenerateCommand), nameof(CancelCommand), nameof(AddFileCommand))]
    public partial bool Busy { get; set; }

    /// <summary>Not making a piece.</summary>
    public bool Idle => !Busy;

    /// <summary>The bar of the piece being made (0.1.61).</summary>
    public MusicProgressViewModel Piece { get; }

    /// <summary>"Müziklerim", newest first.</summary>
    public ObservableCollection<MyMusicRowViewModel> Pieces { get; } = [];

    /// <summary>"Müziklerim" has nothing yet.</summary>
    [ObservableProperty]
    public partial bool Empty { get; set; } = true;

    /// <inheritdoc />
    public override async Task ActivateAsync()
    {
        // No default model (K12): the model chosen last time (this session's, else the saved one); the first time the user chooses.
        await Generate.LoadAsync(null, Generate.Model?.Key ?? _session.Settings.MusicPageModel).ConfigureAwait(true);
        await LoadFormAsync().ConfigureAwait(true);
        await LoadPiecesAsync().ConfigureAwait(true);
    }

    /// <inheritdoc />
    public void Say(string status) => Status = status;

    /// <inheritdoc />
    public Task ReloadPiecesAsync() => LoadPiecesAsync();

    /// <inheritdoc />
    public override void CancelWork()
    {
        _work?.Cancel();
        Composer.CancelTranslation();
    }

    /// <summary>Asks for a reference sound (its tempo is measured when the piece is made).</summary>
    [RelayCommand]
    public async Task PickReferenceAsync()
    {
        if (await _files.PickMusicFileAsync().ConfigureAwait(true) is { Length: > 0 } file)
        {
            ReferenceFile = file;
        }
    }

    /// <summary>Forgets the reference sound.</summary>
    [RelayCommand]
    public void ClearReference() => ReferenceFile = string.Empty;

    /// <summary>
    /// Makes the piece and adds it to "Müziklerim". First the chosen model is made ready the way every page does it: used as it is when
    /// installed; otherwise its licence, an online model's key and one confirmation of its downloads (ffmpeg too: it levels the piece), then
    /// the install. Declined or failed: nothing is made, the reason is shown.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanGenerate))]
    public async Task GenerateAsync()
    {
        if (Generate.Model is not { } choice)
        {
            return;
        }

        _work?.Dispose();
        _work = new CancellationTokenSource();
        var token = _work.Token;
        Busy = true;
        Working = true;
        Status = string.Empty;
        var progress = new Progress<string>(stage => Status = _text["music.stage." + stage]);
        try
        {
            // The panel shows the chosen model first: whether it sings decides the plan.
            await SettingsLoading.ConfigureAwait(true);

            // ffmpeg levels every piece (music 5: measured loudness, one gain under a true-peak ceiling), measures and joins the pieces and
            // reads a reference sound's tempo: it is made ready with the model, in the same confirmation.
            var ready = await _gate.PrepareAsync([choice.Model], [ComponentCodes.Ffmpeg], "install.purpose.music_make", null, token).ConfigureAwait(true);
            if (!ready.Ready)
            {
                _logger.LogInformation("Music not made: {Model} is not ready ({Reason})", ModelBase.KeyOf(choice.Model), ready.Reason);
                Status = ready.Reason;
                _activity.Add(ActivityLevel.Warning, ready.Reason);
                return;
            }

            if (!choice.Ready)
            {
                // Installed just now: the list no longer says "not installed".
                await Generate.RefreshAsync().ConfigureAwait(true);
            }

            Status = _text["music.stage.generate"];

            // The panel's values go with the piece and are kept for the model (the next time, here or in a video); the form is kept for the page.
            await Settings.SaveAsync().ConfigureAwait(true);
            var form = Composer.Form;
            await SaveFormAsync(form).ConfigureAwait(true);
            var request = new MusicMakeRequest(choice.Model, form, AskedSeconds, UsesReference ? ReferenceFile : null, PieceTitle)
            {
                Settings = Settings.Model?.Key == choice.Key ? Settings.Values : null,
                TagNames = Composer.TagNames,
            };
            Piece.Begin();
            var reporter = Piece.Reporter;
            var entry = await Task.Run(() => _maker.MakeAsync(request, progress, reporter, token), token).ConfigureAwait(true);
            Status = entry.Usd > 0 ? _text.Format("music.made.paid", entry.Track.Title, _text.Usd(entry.Usd)) : _text.Format("music.made", entry.Track.Title);
            _activity.Add(ActivityLevel.Info, Status);
            PieceTitle = string.Empty;
            await LoadPiecesAsync().ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            Status = _text["music.cancelled"];
        }
        catch (Exception ex) when (ex is MusicGenerationException or ToolInstallException or IOException or UnauthorizedAccessException
            or InvalidOperationException or HttpRequestException or System.ComponentModel.Win32Exception)
        {
            // Every failure of the model comes as a MusicGenerationException (the shared runner names stray ones). The rest happen around it:
            // the install (a download, a failed tool), the key test, the reference sound's ffmpeg not starting, the run not saved, the files.
            _logger.LogError(Core.Activity.LogEvents.OnScreen, ex, "The music could not be made by {Model}", choice.Model.Name);
            Status = _text.Format("music.failed", ex.Message);
            _activity.Add(ActivityLevel.Error, Status);
        }
        finally
        {
            Piece.End();
            Busy = false;
            Working = false;
        }
    }

    /// <summary>Stops the piece being made.</summary>
    [RelayCommand(CanExecute = nameof(Busy))]
    public void Cancel() => _work?.Cancel();

    /// <summary>Adds the user's own audio file to "Müziklerim" (a copy; its licence is the user's).</summary>
    [RelayCommand(CanExecute = nameof(Idle))]
    public async Task AddFileAsync()
    {
        if (await _files.PickMusicFileAsync().ConfigureAwait(true) is not { Length: > 0 } file)
        {
            return;
        }

        try
        {
            var entry = await Task.Run(() => _myMusic.AddFileAsync(file, CancellationToken.None)).ConfigureAwait(true);
            Status = _text.Format("music.added", entry.Track.Title);
            await LoadPiecesAsync().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(Core.Activity.LogEvents.OnScreen, ex, "A music file could not be added to My music");
            Status = _text.Format("music.add_failed", ex.Message);
            _activity.Add(ActivityLevel.Error, Status);
        }
    }

    /// <summary>Opens a piece in the computer's player.</summary>
    [RelayCommand]
    public void Play(MyMusicRowViewModel? row)
    {
        if (row is not null && File.Exists(row.Entry.Track.File))
        {
            _shell.OpenPath(row.Entry.Track.File);
        }
    }

    /// <summary>Removes a piece after a confirmation (its file is deleted for good; a made video keeps its own copy).</summary>
    [RelayCommand]
    public async Task RemoveAsync(MyMusicRowViewModel? row)
    {
        if (row is null || Busy)
        {
            return;
        }

        var answer = await _confirm.AskAsync(_text["music.remove.title"], _text.Format("music.remove.message", row.Title), _text["common.delete"], danger: true)
            .ConfigureAwait(true);
        if (!answer.Confirmed)
        {
            return;
        }

        try
        {
            await Task.Run(() => _myMusic.RemoveAsync(row.Entry.Track.Id, CancellationToken.None)).ConfigureAwait(true);
            Status = _text.Format("music.removed", row.Title);
            await LoadPiecesAsync().ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            _logger.LogError(Core.Activity.LogEvents.OnScreen, ex, "A piece of My music could not be removed");
            Status = _text.Format("music.remove_failed", ex.Message);
            _activity.Add(ActivityLevel.Error, Status);
        }
    }

    /// <summary>
    /// "Sesi temizle" (music 5): the row's chosen cleaner writes a cleaned copy of the piece into Müziklerim; the original stays. A cleaner that
    /// is not installed is installed first, only after the one confirmation that lists its downloads (no model downloads without a yes).
    /// Nothing chosen: the page says to choose one (no default cleaner). Cancel stops it like a piece being made.
    /// </summary>
    [RelayCommand]
    public async Task CleanAsync(MyMusicRowViewModel? row)
    {
        if (row is null || Busy)
        {
            return;
        }

        if (row.Cleaner is not { } option)
        {
            Status = _text.Format("music.clean.choose", row.Title);
            return;
        }

        _work?.Dispose();
        _work = new CancellationTokenSource();
        var token = _work.Token;
        var cleaner = option.Cleaner;
        Busy = true;
        Working = true;
        try
        {
            var ready = await _gate.InstallAsync(cleaner.Components, "install.purpose.music_clean", null, token).ConfigureAwait(true);
            if (!ready.Ready)
            {
                _logger.LogInformation("Sound not cleaned: {Cleaner} is not ready ({Reason})", cleaner.Key, ready.Reason);
                Status = ready.Reason;
                _activity.Add(ActivityLevel.Warning, ready.Reason);
                return;
            }

            Status = _text.Format("music.clean.busy", row.Title, _text[cleaner.NameKey]);
            var title = _text.Format("music.clean.title", row.Title);
            await Task.Run(() => _cleaning.CleanAsync(row.Entry, cleaner, title, token), token).ConfigureAwait(true);
            Status = _text.Format("music.clean.done", row.Title);
            _activity.Add(ActivityLevel.Info, Status);
            await LoadPiecesAsync().ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            Status = _text["music.cancelled"];
        }
        catch (Exception ex) when (ex is MusicGenerationException or ToolInstallException or IOException or UnauthorizedAccessException
            or InvalidOperationException or HttpRequestException or System.ComponentModel.Win32Exception)
        {
            // The cleaner's failures come as MusicGenerationException; the rest happen around it (the install, the files).
            _logger.LogError(Core.Activity.LogEvents.OnScreen, ex, "A piece of My music could not be cleaned by {Cleaner}", cleaner.Key);
            Status = _text.Format("music.clean.failed", ex.Message);
            _activity.Add(ActivityLevel.Error, Status);
        }
        finally
        {
            Busy = false;
            Working = false;
        }
    }

    // The user's choice is kept for the next time the page opens (also after a restart).
    private async Task RememberModelAsync()
    {
        if (Generate.Model is not { } choice || choice.Key == _session.Settings.MusicPageModel)
        {
            return;
        }

        try
        {
            _session.Settings.MusicPageModel = choice.Key;
            await _session.SaveAsync(_session.Settings, CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "The chosen music model could not be remembered");
        }
    }

    private bool CanGenerate() => !Busy && Generate.Model is not null && Composer.HasContent;

    /// <summary>The length asked (seconds).</summary>
    private int AskedSeconds => (int)(Seconds ?? MusicGenerationRules.DefaultSeconds);

    /// <summary>
    /// The piece sings (the written words, or words an online model writes itself): one piece, never joined (review of music 1; as the
    /// producer plans it). Read from what the chosen model is sent (music 2).
    /// </summary>
    private bool Sung => Composer.Sung;

    partial void OnSecondsChanged(decimal? value)
    {
        Settings.SetSeconds(AskedSeconds, Sung);
        PlanLength();
    }

    /// <summary>
    /// Tells the form the planned length of the piece (review of music 2: a model that reads its length in the prompt, Lyria 3.5, is asked it
    /// there, the preview shows it and the piece is made with the same plan; it changes only with the length, the model or whether it sings).
    /// </summary>
    private void PlanLength() =>
        Composer.Seconds = Generate.Model is { } choice ? _maker.Estimate(choice.Model, AskedSeconds, Sung).Seconds : 0;

    partial void OnReferenceFileChanged(string value) => Composer.ReferenceTempo = UsesReference;

    // The page's last form, read once (music 2); a form that cannot be read leaves the empty one.
    private async Task LoadFormAsync()
    {
        if (_formLoaded)
        {
            return;
        }

        _formLoaded = true;
        try
        {
            if (await Task.Run(() => _forms.LoadAsync(CancellationToken.None)).ConfigureAwait(true) is { } form)
            {
                Composer.Load(form);
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or System.Text.Json.JsonException
            or System.Data.Common.DbException)
        {
            _logger.LogWarning(ex, "The music page's last form could not be read; it starts empty");
        }
    }

    private async Task SaveFormAsync(IMusicPromptForm form)
    {
        try
        {
            await Task.Run(() => _forms.SaveAsync(form, CancellationToken.None)).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or System.Data.Common.DbException)
        {
            _logger.LogWarning(ex, "The music page's form could not be kept");
        }
    }

    // The panel keeps the values of the model shown until now, then shows the chosen one (fills run one after the other).
    private async Task ShowSettingsAsync(Task previous)
    {
        await previous.ConfigureAwait(true);
        await Settings.SaveAsync().ConfigureAwait(true);
        await Settings.ShowAsync(Generate.Model?.Model, AskedSeconds, Sung).ConfigureAwait(true);
    }

    private async Task LoadPiecesAsync()
    {
        IReadOnlyList<MyMusicEntry> entries;
        try
        {
            entries = await Task.Run(() => _myMusic.ListAsync(CancellationToken.None)).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "My music could not be read");
            entries = [];
        }

        // Music 5: every row offers the app's sound cleaners, a cleaner not installed marked so (it is installed after a yes when used).
        IReadOnlyList<IMusicCleanerOption> cleaners = _cleaning.Cleaners
            .Select(c => new MusicCleanerOption(c, c.Ready ? _text[c.NameKey] : _text.Format("music.clean.not_installed", _text[c.NameKey])))
            .ToList<IMusicCleanerOption>();
        Pieces.Clear();
        foreach (var entry in entries)
        {
            Pieces.Add(new MyMusicRowViewModel(entry, _labels.PieceDetail(entry, full: true), cleaners, _editor, this));
        }

        Empty = Pieces.Count == 0;
    }
}
