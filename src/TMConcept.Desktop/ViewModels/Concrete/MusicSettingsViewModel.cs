using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Music;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The chosen music model's settings and notes under the model choice of the "Müzik üret" page (music 1, 2 Dec 2026; TODO 2, 3, 7): a row per
/// setting the model declares (<see cref="IMusicModel.Settings"/>), filled with the values saved for the model (recommended ones the first
/// time), a short note when the model does not understand the interface's language ("istemi İngilizce yazın; bilmiyorsanız çeviri kullanın"),
/// what the model makes of the asked length (its longest piece, how many pieces are joined; written words are sung once, in one piece).
/// Everything comes from the model's contract: a new model changes nothing here. Music 2: the tags its words understand moved to the words
/// box of the prompt form (<see cref="MusicLyricsViewModel"/>), where they are put in the words.
/// </summary>
public sealed partial class MusicSettingsViewModel : ViewModelBase
{
    private readonly IMusicSettingRowMaker _rows;
    private readonly IMusicModelSettings _store;
    private readonly IMusicGenerators _generators;
    private readonly IMusicLengthPlanner _planner;
    private readonly IAppText _text;
    private readonly ILogger<MusicSettingsViewModel> _logger;
    private int _seconds = MusicGenerationRules.DefaultSeconds;
    private bool _words;

    /// <summary>Creates the empty panel (<see cref="ShowAsync"/> fills it).</summary>
    public MusicSettingsViewModel(IMusicSettingRowMaker rows, IMusicModelSettings store, IMusicGenerators generators, IMusicLengthPlanner planner, IAppText text,
        ILogger<MusicSettingsViewModel> logger)
    {
        _rows = rows;
        _store = store;
        _generators = generators;
        _planner = planner;
        _text = text;
        _logger = logger;
    }

    /// <summary>A value was changed by the user (or "Önerilenlere dön"); not raised while the panel is filled (music 3: the video page saves then).</summary>
    public event EventHandler? ValuesChanged;

    /// <summary>The chosen model's settings, in its order.</summary>
    public ObservableCollection<MusicSettingRowViewModelBase> Rows { get; } = [];

    /// <summary>The model shown (null = none chosen); the page reads what it can do from here (its words, its length).</summary>
    [ObservableProperty]
    public partial IMusicModel? Model { get; private set; }

    /// <summary>A model is shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Empty))]
    public partial bool HasModel { get; private set; }

    /// <summary>The shown model has settings.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Empty))]
    public partial bool HasRows { get; private set; }

    /// <summary>The shown model has no settings ("Bu modelin ayarı yok.").</summary>
    public bool Empty => HasModel && !HasRows;

    /// <summary>The yellow note when the model does not understand the interface's language (empty otherwise).</summary>
    [ObservableProperty]
    public partial string LanguageNote { get; private set; } = string.Empty;

    /// <summary>What the model makes of the asked length (its longest piece; how many pieces are joined; a loop).</summary>
    [ObservableProperty]
    public partial string LengthNote { get; private set; } = string.Empty;

    /// <summary>The values as shown (what a piece is made with and what is saved).</summary>
    public MusicSettingValues Values => new(Rows.ToDictionary(r => r.Key, r => r.Value, StringComparer.Ordinal));

    /// <summary>
    /// Shows <paramref name="model"/>'s settings with its saved values and the notes for <paramref name="seconds"/> (null = none);
    /// <paramref name="words"/>: words are written to be sung ("Instrumental" off), sung when the model sings words.
    /// </summary>
    public async Task ShowAsync(CatalogModel? model, int seconds, bool words)
    {
        _seconds = seconds;
        _words = words;
        Model = model is not null && _generators.For(model) is { } generator ? generator.Model(model) : null;
        Rows.Clear();
        HasModel = Model is not null;
        if (Model is null)
        {
            HasRows = false;
            LanguageNote = LengthNote = string.Empty;
            return;
        }

        var shown = Model;
        var values = await LoadAsync(shown).ConfigureAwait(true);
        if (!ReferenceEquals(shown, Model))
        {
            // Another model was chosen meanwhile: its own call fills the panel.
            return;
        }

        foreach (var setting in shown.Settings)
        {
            var row = _rows.Make(setting);
            row.Value = values.Of(setting);
            row.Changed += (_, _) => ValuesChanged?.Invoke(this, EventArgs.Empty);
            Rows.Add(row);
        }

        HasRows = Rows.Count > 0;
        Notes();
    }

    /// <summary>The asked length or the written words changed: the length note follows them (<paramref name="words"/> as in <see cref="ShowAsync"/>).</summary>
    public void SetSeconds(int seconds, bool words)
    {
        _seconds = seconds;
        _words = words;
        if (Model is not null)
        {
            Notes();
        }
    }

    /// <summary>Keeps the shown values for the shown model (the next time it is chosen, here or by a video); a failure is logged.</summary>
    public async Task SaveAsync()
    {
        if (Model is not { } model || Rows.Count == 0)
        {
            return;
        }

        try
        {
            await _store.SaveAsync(model, Values, CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or System.Data.Common.DbException)
        {
            _logger.LogWarning(ex, "The settings of the music model {Model} could not be saved", model.Key);
        }
    }

    /// <summary>Puts every recommended value back.</summary>
    [RelayCommand]
    public void ResetAll()
    {
        foreach (var row in Rows)
        {
            row.Reset();
        }
    }

    private async Task<MusicSettingValues> LoadAsync(IMusicModel model)
    {
        try
        {
            return await _store.LoadAsync(model, CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or System.Data.Common.DbException)
        {
            _logger.LogWarning(ex, "The saved settings of the music model {Model} could not be read; the recommended values are shown", model.Key);
            return MusicSettingValues.Recommended;
        }
    }

    private void Notes()
    {
        var abilities = Model!.Abilities;
        LanguageNote = abilities.Understands(_text.Language) || abilities.PromptLanguages.Count == 0
            ? string.Empty
            : _text.Format("music.language.note", string.Join(_text["music.language.or"], abilities.PromptLanguages.Select(Language)),
                Language(abilities.PromptLanguages[0]));
        // Written words are sung once (review of music 1: the note planned without them and promised pieces that were never made).
        var sung = _words && abilities.Lyrics;
        var plan = _planner.Plan(abilities, _seconds, sung);
        var asked = Math.Clamp(_seconds, MusicGenerationRules.MinSeconds, MusicGenerationRules.MaxSeconds);
        var line = _text.Format("music.length." + abilities.Length.ToString().ToLowerInvariant(), abilities.MaxSeconds);
        if (plan.Pieces.Count > 1)
        {
            line += " " + _text.Format("music.length.pieces", plan.Seconds, plan.Pieces.Count, plan.CrossfadeSeconds);
        }
        else if (!plan.Joins && asked > plan.Seconds)
        {
            line += " " + _text.Format(sung ? "music.length.sung" : "music.length.loop", plan.Seconds);
        }

        LengthNote = line;
    }

    private string Language(string code) => _text.Has("music.language." + code) ? _text["music.language." + code] : code;
}
