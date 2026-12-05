using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Profiles;
using TMConcept.Core.Styles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Search;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The profile's (the series') reference video and background music on the video page's model choice (0.1.54, the developer: the template
/// rarely changes — colours, the channel's look — while the reference video and the music change from video to video, so they left the
/// template). Every change is saved for the profile (<see cref="Changed"/>; the page asks <see cref="SaveAsync"/>) and each video takes it as
/// it is stored when it starts (<see cref="ReadAsync"/>; S1: a section of the page from DI, <see cref="IVideoChoiceSection"/>). The reference
/// video by file or address.
/// S2 (28 Nov 2026): the sources are the DI handlers (<see cref="IMusicSourceCatalog"/>); the form shows the parts the chosen one asks for
/// (<see cref="IMusicSourceHandler.Inputs"/>) and the choice is the handler's (<see cref="IMusicSourceHandler.Compose"/>), never a branch on the source.
/// Music 3 (3 Dec 2026; TODO "video sayfası müziği" (4), report <c>concept-sahne-muzik-plani</c> §4.2): no music, the user's own file (at the
/// top; the ready library with the Openverse search right under it, K23-a), a piece of "Müziklerim" from a searchable list
/// (<see cref="MyMusic"/>, 100 pieces and more) or music made by a model of ONE list, local and online together in the "Müzik üret" page's
/// order (<see cref="Music"/>), with the same model settings panel (<see cref="Settings"/>, values kept per model, the video reads them) and
/// the same prompt form (<see cref="Composer"/>; each video's scene plan fills only what it leaves open). The level stays in dB, the ducking
/// is a share of the level (0–100 %, default 50) and the fade-out in seconds. A music model is chosen like every other model: one not
/// installed yet is installed, after one confirmation together with the video's other downloads, when the video starts
/// (<see cref="GeneratedModel"/>). No default model (K12): a profile without a chosen music model shows "choose a model" and the video asks
/// for one (<see cref="VideoStyleProblem.MusicModelMissing"/>). The parts come from <see cref="IMusicFormFactory"/> and
/// <see cref="ISearchPickers"/>; nothing is made with <c>new</c> here.
/// </summary>
public sealed partial class VideoMediaViewModel : ViewModelBase, IVideoChoiceSection, IDisposable
{
    private readonly IMusicFormFactory _forms;
    private readonly Dialogs.IFilePicker _files;
    private readonly IProfileChoiceStore<VideoMedia> _store;
    private readonly IChoiceProblems<VideoMedia> _checks;
    private readonly IMyMusic _myMusic;
    private readonly Music.IMusicChoiceText _labels;
    private readonly IMusicSourceCatalog _sources;
    private readonly IMusicFileUsage _usage;
    private readonly Startup.ICurrentProfile _session;
    private readonly Core.Videos.IJobShape _shape;
    private readonly IAppText _text;
    private readonly ILogger<VideoMediaViewModel> _logger;
    private bool _loaded;
    private VideoMusic _music = new();
    private bool _filling;
    private MusicSourceChoice? _lastSource;

    // The Openverse track file the stored choice names (from the last load or save): a save that leaves it is the moment it may go (0.1.76 L1).
    private string? _savedPicked;

    // The prompt form and its tag names as the choice holds them: the loaded ones until the user changes the form (or its model), so a choice
    // shown and not touched is the stored one exactly (the preview is what a starting video reads; the form would fill an empty words
    // language with the interface's).
    private MusicPromptForm _form = new();
    private IReadOnlyDictionary<string, IReadOnlyList<string>> _tagNames = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>Creates the empty form (<see cref="LoadAsync(VideoMedia)"/> fills it).</summary>
    public VideoMediaViewModel(IMusicFormFactory forms, Dialogs.IFilePicker files, IMyMusic myMusic, Music.IMusicChoiceText labels,
        IAppText text, IProfileChoiceStore<VideoMedia> store, IChoiceProblems<VideoMedia> checks, IMusicSourceCatalog sources, IMusicFileUsage usage,
        Startup.ICurrentProfile session, ISearchPickers pickers, ILogger<VideoMediaViewModel> logger, Core.Videos.IJobShape shape)
    {
        ArgumentNullException.ThrowIfNull(forms);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(myMusic);
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(checks);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(usage);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(pickers);
        ArgumentNullException.ThrowIfNull(shape);
        _forms = forms;
        _files = files;
        _myMusic = myMusic;
        _labels = labels;
        _text = text;
        _store = store;
        _checks = checks;
        _sources = sources;
        _usage = usage;
        _session = session;
        _shape = shape;
        _logger = logger;
        MusicSources = [];
        Music = forms.Generate();
        Settings = forms.Settings();
        Composer = forms.Composer();
        MyMusic = pickers.Create<IMusicTrackOption>("media.mine.choose");
        Music.Chosen += OnModelChosen;
        Music.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MusicGenerateViewModel.Model))
            {
                SettingsLoading = ShowSettingsAsync(SettingsLoading);
            }
        };
        Settings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MusicSettingsViewModel.Model))
            {
                // The panel now shows the chosen model: the form shows the fields it reads, its tags and whether it sings.
                Composer.Show(Settings.Model);
            }
        };
        Settings.ValuesChanged += (_, _) => Raise();
        Composer.Changed += (_, _) =>
        {
            Settings.SetSeconds(TargetSeconds, Composer.Sung);
            if (!_filling)
            {
                _form = MusicPromptForm.Of(Composer.Form);
                _tagNames = Composer.Words.NameLists;
            }

            Raise();
        };
        MyMusic.Chosen += (_, _) =>
        {
            MusicNote = string.Empty;
            Raise();
        };
        MusicSource = Choice(sources.All[0], true);
    }

    /// <summary>A change worth saving (not while the form is filled).</summary>
    public event EventHandler? Changed;

    /// <inheritdoc />
    public int Order => 30;

    /// <inheritdoc />
    public VideoChoicePlacement Placement => VideoChoicePlacement.Models;

    /// <inheritdoc />
    /// <remarks>
    /// The music model (0.1.55) is made ready like the step models: its licence and an online model's key are asked, its downloads go into
    /// the same one confirmation as the others.
    /// </remarks>
    public IReadOnlyList<CatalogModel> RequiredModels => GeneratedModel is { } music ? [music] : [];

    /// <summary>The library music's part of the form; null before the first load.</summary>
    [ObservableProperty]
    public partial MusicPickerViewModel? MusicPicker { get; set; }

    /// <summary>The reference video's part of the form; null before the first load.</summary>
    [ObservableProperty]
    public partial ReferenceVideoViewModel? ReferenceVideo { get; set; }

    /// <summary>The music sources (the library enabled only when installed).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<MusicSourceChoice> MusicSources { get; set; }

    /// <summary>Where the background music comes from.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MusicOn), nameof(MusicOwnFile), nameof(MusicLibrary), nameof(MusicGenerated), nameof(MusicMine), nameof(MyMusicEmpty))]
    public partial MusicSourceChoice MusicSource { get; set; }

    /// <summary>A short note under the source: why a source cannot be chosen yet (empty = nothing to say).</summary>
    [ObservableProperty]
    public partial string MusicNote { get; set; } = string.Empty;

    /// <summary>
    /// The music models, local and online in ONE list (music 3: the "Müzik üret" page's list and order — what runs here, online, red last —
    /// with the local models' install state and card note and the online ones' prices), and the chosen one.
    /// </summary>
    public MusicGenerateViewModel Music { get; }

    /// <summary>The chosen model's settings, its language note and what it makes of the profile's length (music 3: the music page's panel).</summary>
    public MusicSettingsViewModel Settings { get; }

    /// <summary>
    /// What generated music is asked to be (music 3: the music page's prompt form; each video's scene plan fills only what it leaves open:
    /// a mood, a genre without words, a tempo).
    /// </summary>
    public MusicComposerViewModel Composer { get; }

    /// <summary>The settings panel's last fill (a model chosen; a save waits for it, so the panel's values are the chosen model's).</summary>
    public Task SettingsLoading { get; private set; } = Task.CompletedTask;

    /// <summary>The pieces of "Müziklerim" in a searchable list (music 3: 100 pieces and more), and the chosen one.</summary>
    public ISearchablePicker<IMusicTrackOption> MyMusic { get; }

    /// <summary>The chosen source asks for a piece of "Müziklerim".</summary>
    public bool MusicMine => Asks(MusicInputs.MyTrack);

    /// <summary>"Müziklerim" is the source and has nothing yet.</summary>
    public bool MyMusicEmpty => MusicMine && MyMusic.Empty;

    /// <summary>The chosen source asks for a track of the ready library.</summary>
    public bool MusicLibrary => Asks(MusicInputs.LibraryTrack);

    /// <summary>The chosen source makes the music with a model (its list, settings and prompt form are shown).</summary>
    public bool MusicGenerated => Asks(MusicInputs.Model);

    /// <summary>The music has settings to show.</summary>
    public bool MusicOn => MusicSource?.Handler.Plays ?? false;

    /// <summary>The chosen source asks for the user's own file.</summary>
    public bool MusicOwnFile => Asks(MusicInputs.File);

    /// <summary>
    /// The music model the profile's choice makes its music with (the chosen model of the one list; null for any other source): a video
    /// makes it ready (licence, key, its downloads in the video's one confirmation) before it starts.
    /// </summary>
    public CatalogModel? GeneratedModel => !_loaded || MusicSource is null ? null : MusicSource.Handler.Model(ToMedia().Music);

    /// <summary>The own music file's full path.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MusicFileName))]
    public partial string MusicFile { get; set; } = string.Empty;

    /// <summary>The chosen file's name, or "no file chosen".</summary>
    public string MusicFileName => MusicFile.Length > 0 ? Path.GetFileName(MusicFile) : _text["styles.music.no_file"];

    /// <summary>The attribution the track asks for.</summary>
    [ObservableProperty]
    public partial string MusicAttribution { get; set; } = string.Empty;

    /// <summary>The music's level where nobody speaks (dB).</summary>
    [ObservableProperty]
    public partial decimal? MusicLevel { get; set; } = (decimal)MusicMixDefaults.LevelDb;

    /// <summary>How much lower the music is under narration (music 3: 0–100 % of its level; 50 = half, the default).</summary>
    [ObservableProperty]
    public partial decimal? MusicDuck { get; set; } = (decimal)MusicMixDefaults.DuckPercent;

    /// <summary>The deepest ducking offered (%: silent under narration).</summary>
    public double MaxDuck => MusicMixDefaults.MaxDuckPercent;

    /// <summary>The fade-out at the end of the video (seconds).</summary>
    [ObservableProperty]
    public partial decimal? MusicFadeOut { get; set; } = (decimal)MusicMixDefaults.FadeOutSeconds;

    // The job's planned length (the length note of the settings panel; the video's own length decides the piece), read through the job shape
    // (0.1.89); no profile = the music's default length.
    private int TargetSeconds => _session.Profile is { } profile && _shape.SecondsOf(new Core.Videos.JobShapeSource(profile, null)) is > 0 and var seconds ? seconds : MusicGenerationRules.DefaultSeconds;

    /// <summary>Fills the form from <paramref name="media"/> (a profile's choice; nothing is saved by the filling).</summary>
    public async Task LoadAsync(VideoMedia media)
    {
        ArgumentNullException.ThrowIfNull(media);
        var mine = await ReadMineAsync().ConfigureAwait(true);
        var music = media.Music ?? new VideoMusic();
        _filling = true;
        try
        {
            // The one list (music 3), in the music page's order; the stored model chosen when it is still listed (no default model).
            await Music.LoadAsync(null, music.Generator).ConfigureAwait(true);
            _loaded = true;
            _music = music;
            _savedPicked = PickedFile(music);
            if (MusicPicker is { } oldPicker)
            {
                oldPicker.PropertyChanged -= OnPickerChanged;
                oldPicker.Dispose();
            }

            var stored = _sources.Find(_music.Source);
            MusicPicker = _forms.Picker(stored?.Inputs.HasFlag(MusicInputs.LibraryTrack) == true ? _music.Track : null);
            MusicPicker.PropertyChanged += OnPickerChanged;
            if (ReferenceVideo is { } oldReference)
            {
                oldReference.PropertyChanged -= OnReferenceChanged;
                oldReference.Dispose();
            }

            ReferenceVideo = _forms.Reference(media.Reference);
            ReferenceVideo.PropertyChanged += OnReferenceChanged;
            // The stored piece only (review of music 3): one that left "Müziklerim" is never replaced silently by the newest — the shown piece
            // would not be the stored one, the video would stop on the gone id and the next unrelated save would store the newest. The list
            // shows its placeholder and the note says why; the video's check asks for a piece. The newest is offered when the user switches.
            var storedMine = stored?.Inputs.HasFlag(MusicInputs.MyTrack) == true;
            MyMusic.Load(mine, storedMine ? Mine(mine, _music.Track?.Id) : null);
            _form = music.Form ?? new MusicPromptForm();
            _tagNames = (music.TagNames ?? []).ToDictionary(n => n.Key, n => (IReadOnlyList<string>)n.Value, StringComparer.Ordinal);
            Composer.Load(_form);
            MusicSources = SourceChoices();
            MusicSource = MusicSources.FirstOrDefault(c => c.Handler == stored) ?? MusicSources[0];
            _lastSource = MusicSource;
            MusicFile = _music.File;
            MusicAttribution = _music.Attribution;
            MusicLevel = (decimal)Math.Round(_music.LevelDb, 1);
            MusicDuck = (decimal)Math.Round(_music.DuckPercent, 0);
            MusicFadeOut = (decimal)Math.Round(_music.FadeOutSeconds, 1);
            MusicNote = storedMine && _music.Track is not null && MyMusic.Selected is null ? _text["media.mine.gone"] : string.Empty;
            SettingsLoading = ShowSettingsAsync(SettingsLoading);
            await SettingsLoading.ConfigureAwait(true);
        }
        finally
        {
            _filling = false;
        }

        OnPropertyChanged(nameof(MyMusicEmpty));
    }

    /// <summary>
    /// Reads "Müziklerim" again (a piece made or added on the music page, or kept by a video) and the models' install state (a model installed
    /// by a video or the music page no longer says "not installed"); the chosen piece and model stay when they are still there.
    /// </summary>
    public async Task RefreshMineAsync()
    {
        var mine = await ReadMineAsync().ConfigureAwait(true);
        var chosen = MyMusic.Selected?.Track?.Id;
        _filling = true;
        try
        {
            if (_loaded)
            {
                // A model installed meanwhile may be shown anew: its panel and form are filled before the choice listens again.
                await Music.RefreshAsync().ConfigureAwait(true);
                await SettingsLoading.ConfigureAwait(true);
            }

            // The chosen piece only (review of music 3: one that left meanwhile is not replaced silently by the newest; the note says so).
            MyMusic.Load(mine, Mine(mine, chosen));
            if (MusicMine && chosen is not null && MyMusic.Selected is null)
            {
                MusicNote = _text["media.mine.gone"];
            }
        }
        finally
        {
            _filling = false;
        }

        OnPropertyChanged(nameof(MyMusicEmpty));
    }

    /// <inheritdoc />
    public async Task LoadAsync(ChoiceScope? scope, CancellationToken cancellationToken) =>
        await LoadAsync(scope is { } kept ? await _store.GetAsync(kept, cancellationToken).ConfigureAwait(true) : new VideoMedia()).ConfigureAwait(true);

    /// <inheritdoc />
    public Task RefreshAsync(CancellationToken cancellationToken) => RefreshMineAsync();

    /// <inheritdoc />
    /// <remarks>Music 3: the chosen model's settings are kept for the model as the panel shows them (the video reads them from there).</remarks>
    public async Task SaveAsync(ChoiceScope scope, CancellationToken cancellationToken)
    {
        await SettingsLoading.ConfigureAwait(true);
        if (MusicGenerated)
        {
            await Settings.SaveAsync().ConfigureAwait(true);
        }

        var media = ToMedia();
        await _store.SaveAsync(scope, media, cancellationToken).ConfigureAwait(true);
        _logger.LogInformation("Profile music saved: {Source}{Reference}", media.Music.Source, media.Reference is null ? string.Empty : ", with a reference video");
        await ForgetUnusedPicksAsync(media, cancellationToken).ConfigureAwait(true);

        // What the video will refuse is said in the log as soon as it is chosen (the page's checklist names a missing own file too).
        if (_checks.Problems(media) is { Count: > 0 } problems)
        {
            _logger.LogWarning("The profile's music cannot be used yet: {Problems}", string.Join(", ", problems));
        }
    }

    /// <inheritdoc />
    public async Task ReadAsync(ChoiceScope scope, VideoSettingsBuilder builder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Media = await _store.GetAsync(scope, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void ApplyCurrent(VideoSettingsBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Media = ToMedia();
    }

    /// <inheritdoc />
    public void Follow(IVideoSettings? preview)
    {
        // The music and reference do not depend on the other choices.
    }

    /// <summary>The form as the profile's choice (the chosen source's handler takes the parts it uses).</summary>
    public VideoMedia ToMedia() => new()
    {
        Music = (MusicSource?.Handler ?? _sources.All[0]).Compose(new MusicFormValues(
            File: MusicFile.Trim(),
            Attribution: MusicAttribution.Trim(),
            LevelDb: (double)Math.Clamp(MusicLevel ?? (decimal)MusicMixDefaults.LevelDb, (decimal)MusicMixDefaults.MinLevelDb, (decimal)MusicMixDefaults.MaxLevelDb),
            DuckPercent: (double)Math.Clamp(MusicDuck ?? (decimal)MusicMixDefaults.DuckPercent, 0m, (decimal)MusicMixDefaults.MaxDuckPercent),
            FadeOutSeconds: (double)Math.Clamp(MusicFadeOut ?? (decimal)MusicMixDefaults.FadeOutSeconds, 0m, (decimal)MusicMixDefaults.MaxFadeOutSeconds),
            LibraryTrack: MusicPicker?.Track,
            MyTrack: MyMusic.Selected?.Track,
            Model: Music.Model?.Key ?? string.Empty,
            Form: _form,
            TagNames: _tagNames)),
        Reference = ReferenceVideo?.Profile,
    };

    /// <summary>Asks for the own music file.</summary>
    [RelayCommand]
    public async Task PickMusicAsync()
    {
        if (await _files.PickMusicFileAsync().ConfigureAwait(true) is { Length: > 0 } file)
        {
            MusicFile = file;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        MusicPicker?.Dispose();
        ReferenceVideo?.Dispose();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);
        if (_filling || e.PropertyName is not (nameof(MusicSource) or nameof(MusicFile) or nameof(MusicAttribution) or nameof(MusicLevel)
            or nameof(MusicDuck) or nameof(MusicFadeOut)))
        {
            return;
        }

        if (e.PropertyName == nameof(MusicSource))
        {
            // The ready library (data, not a model) can be chosen only once installed (rule 18: never downloaded by itself). A music model is
            // chosen as it is and installed when the video starts, like every other model.
            if (MusicLibrary && MusicPicker is not { Ready: true } && _lastSource is not null && _lastSource.Handler != MusicSource.Handler)
            {
                MusicNote = _text["styles.music.library.not_ready"];
                _filling = true;
                MusicSource = _lastSource;
                _filling = false;
                return;
            }

            MusicNote = string.Empty;
            _lastSource = MusicSource;

            // The user switched to "Müziklerim" without a piece shown: the newest is offered (the list opens on it; another is a few letters away).
            if (MusicMine && MyMusic.Selected is null && MyMusic.Options.Count > 0)
            {
                MyMusic.Load(MyMusic.Options, MyMusic.Options[0]);
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private bool Asks(MusicInputs input) => MusicSource?.Handler.Inputs.HasFlag(input) ?? false;

    // A change of a part (a model, a setting, the prompt form, a piece) the user made: saved like a change of the form's own fields.
    private void Raise()
    {
        if (!_filling)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // The piece of the list with the id (null when none or no longer there).
    private static IMusicTrackOption? Mine(IReadOnlyList<IMusicTrackOption> mine, string? id) =>
        id is null ? null : mine.FirstOrDefault(o => o.Track?.Id == id);

    private async Task<IReadOnlyList<IMusicTrackOption>> ReadMineAsync()
    {
        try
        {
            var entries = await Task.Run(() => _myMusic.ListAsync(CancellationToken.None)).ConfigureAwait(true);
            return entries.Select(e => (IMusicTrackOption)new MusicTrackOption(e.Track, e.Track.Title, _labels.PieceDetail(e, full: false))).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "My music could not be read");
            return [];
        }
    }

    // The panel keeps the values of the model shown until now, then shows the chosen one (fills run one after the other).
    private async Task ShowSettingsAsync(Task previous)
    {
        await previous.ConfigureAwait(true);
        await Settings.SaveAsync().ConfigureAwait(true);
        await Settings.ShowAsync(Music.Model?.Model, TargetSeconds, Composer.Sung).ConfigureAwait(true);
    }

    /// <summary>
    /// After a save (0.1.76 L1, the developer 1 Dec 2026: no question): the Openverse track the stored choice named before and the ones this
    /// form downloaded and left are deleted for good when no profile and no video uses them (<see cref="IMusicFileUsage"/> decides). A
    /// failure is only logged; the choice is saved. 0.1.76: nothing is deleted while a video is being made (its settings may name a track
    /// that is not yet copied into its work folder; the files stay offered for the next save, and the start-up sweep or the storage page
    /// takes them later), and the track the form's picker still shows is never taken while the form is open (a brief switch of the music
    /// source does not lose it; the start-up sweep takes it when it is still unused at the next start).
    /// </summary>
    private async Task ForgetUnusedPicksAsync(VideoMedia media, CancellationToken cancellationToken)
    {
        var current = PickedFile(media.Music);
        var shown = MusicPicker?.Track?.File;
        var left = (MusicPicker?.Downloaded ?? []).Append(_savedPicked)
            .Where(f => f is not null && !string.Equals(f, current, StringComparison.Ordinal) && !string.Equals(f, shown, StringComparison.Ordinal))
            .Select(f => f!).Distinct(StringComparer.Ordinal).ToList();
        if (_session.WorkRunning)
        {
            _logger.LogInformation("A video is being made: the Openverse tracks the profile left are checked at a later save or the next start");
            return;
        }

        _savedPicked = current;
        if (left.Count == 0)
        {
            return;
        }

        try
        {
            await _usage.DeleteUnusedAsync(left, cancellationToken).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is not (OperationCanceledException or OutOfMemoryException))
        {
            _logger.LogWarning(ex, "The Openverse tracks the profile left could not be checked; the next start tries again");
            return;
        }

        foreach (var file in left)
        {
            if (File.Exists(file))
            {
                // Still used elsewhere: not checked again at every save of this form.
                MusicPicker?.Release(file);
            }
            else
            {
                MusicPicker?.Forget(file);
            }
        }
    }

    // The file of an Openverse track the music names (null for any other music).
    private static string? PickedFile(VideoMusic music) =>
        music.Track is { } track && track.Id.StartsWith(MusicLibraryRules.OpenversePrefix, StringComparison.Ordinal) && track.File.Length > 0 ? track.File : null;

    private void Rebuild()
    {
        var chosen = MusicSource?.Handler;
        _filling = true;
        MusicSources = SourceChoices();
        MusicSource = MusicSources.FirstOrDefault(c => c.Handler == chosen) ?? MusicSources[0];
        _lastSource = MusicSource;
        _filling = false;
    }

    private void OnPickerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MusicPickerViewModel.Ready))
        {
            Rebuild();
            if (MusicPicker is { Ready: true })
            {
                MusicNote = string.Empty;
            }
        }
        else if (e.PropertyName == nameof(MusicPickerViewModel.SelectedTrack) && !_filling && MusicLibrary)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // A model the user chose saves the profile's music (filling the list never does).
    private void OnModelChosen(object? sender, EventArgs e) => Raise();

    private void OnReferenceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ReferenceVideoViewModel.Profile) && !_filling)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // A source that asks for a model is listed only when there is one; one that asks for a library track can be chosen only once the library
    // is installed.
    private List<MusicSourceChoice> SourceChoices() => _sources.All
        .Where(h => !h.Inputs.HasFlag(MusicInputs.Model) || Music.Models.Count > 0)
        .Select(h => Choice(h, !h.Inputs.HasFlag(MusicInputs.LibraryTrack) || MusicPicker is { Ready: true }))
        .ToList();

    private MusicSourceChoice Choice(IMusicSourceHandler handler, bool enabled) =>
        new(handler, _text.Has(handler.LabelKey) ? _text[handler.LabelKey] : handler.Source.ToString(), enabled);
}
