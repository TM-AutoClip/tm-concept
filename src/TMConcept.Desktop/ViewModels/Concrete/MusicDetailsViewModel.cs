using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The "Ayrıntılar" part of the music prompt form (music 2, 3 Dec 2026; report <c>concept-sahne-muzik-plani</c> §5): genre and subgenre, moods,
/// instruments (the list's and the user's own), tempo (empty = the genre's range), key, voice, structure, themes to focus on and to leave out.
/// Every choice is the English word a model reads with its text on screen (<see cref="IMusicPromptVocabulary"/>). Only the fields the chosen
/// model reads are shown (<see cref="Show"/> with its <see cref="IMusicAbilities.Fields"/>); the voice only for a sung piece, from the model's
/// own voices when its documentation names them (<see cref="ShowVocals"/>, review of music 2). Any change raises <see cref="Changed"/>, so the
/// form shows again what is sent. No time signature: no model reads one in its prompt (review of music 2).
/// </summary>
public sealed partial class MusicDetailsViewModel : ViewModelBase
{
    /// <summary>The slowest tempo offered (ACE-Step's tutorial: 30–300 BPM).</summary>
    public const int MinBpm = 30;

    /// <summary>The fastest tempo offered.</summary>
    public const int MaxBpm = 300;

    private readonly IMusicPromptVocabulary _words;
    private readonly IAppText _text;
    private readonly ChoiceOption _none;
    private MusicPromptField _fields;
    private bool _sung;

    // A voice asked by a form while the shown list lacks it (the page's last form read before the model is shown): chosen once a list has it.
    private string _askedVocal = string.Empty;

    /// <summary>Creates the empty part (nothing chosen) over the form's choices.</summary>
    public MusicDetailsViewModel(IMusicPromptVocabulary words, IAppText text)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(text);
        _words = words;
        _text = text;
        _none = new ChoiceOption(string.Empty, text["music.none"]);
        Genres = Options(words.Genres);
        Subgenres = [_none];
        Keys = Options(words.Keys);
        Vocals = Options(words.Vocals);
        Structures = Options(words.Structures);
        Genre = Subgenre = Key = Vocal = Structure = _none;
        Moods = [.. words.Moods.Select(Chip)];
        Instruments = [.. words.Instruments.Select(Chip)];
        foreach (var chip in Moods.Concat(Instruments))
        {
            chip.PropertyChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        }

        foreach (var list in new[] { OwnInstruments, FocusThemes, ExcludedThemes })
        {
            list.CollectionChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Something that is sent changed.</summary>
    public event EventHandler? Changed;

    /// <summary>The genres ("—" first).</summary>
    public IReadOnlyList<ChoiceOption> Genres { get; }

    /// <summary>The chosen genre.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TempoHint))]
    public partial ChoiceOption? Genre { get; set; }

    /// <summary>The chosen genre's subgenres ("—" first).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChoiceOption> Subgenres { get; private set; }

    /// <summary>The chosen subgenre.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TempoHint))]
    public partial ChoiceOption? Subgenre { get; set; }

    /// <summary>The moods.</summary>
    public IReadOnlyList<MusicChipViewModel> Moods { get; }

    /// <summary>The instruments of the list.</summary>
    public IReadOnlyList<MusicChipViewModel> Instruments { get; }

    /// <summary>The user's own instruments.</summary>
    public ObservableCollection<ChoiceOption> OwnInstruments { get; } = [];

    /// <summary>The instrument being written.</summary>
    [ObservableProperty]
    public partial string InstrumentEntry { get; set; } = string.Empty;

    /// <summary>The themes to focus on.</summary>
    public ObservableCollection<ChoiceOption> FocusThemes { get; } = [];

    /// <summary>The theme to focus on being written.</summary>
    [ObservableProperty]
    public partial string FocusEntry { get; set; } = string.Empty;

    /// <summary>The themes to leave out.</summary>
    public ObservableCollection<ChoiceOption> ExcludedThemes { get; } = [];

    /// <summary>The theme to leave out being written.</summary>
    [ObservableProperty]
    public partial string ExcludedEntry { get; set; } = string.Empty;

    /// <summary>The tempo asked (null = the genre's range).</summary>
    [ObservableProperty]
    public partial decimal? Bpm { get; set; }

    /// <summary>A reference sound's measured tempo is used: the tempo box is closed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TempoHint), nameof(TempoOpen))]
    public partial bool ReferenceTempo { get; set; }

    /// <summary>The tempo box can be written in (no reference sound).</summary>
    public bool TempoOpen => !ReferenceTempo;

    /// <summary>What an empty tempo box means ("Boşsa türün aralığı: 100–130 BPM"), or that the reference sound's tempo is used.</summary>
    public string TempoHint => ReferenceTempo ? _text["music.tempo.reference"]
        : Range() is { } range ? _text.Format("music.tempo.genre", range.Min, range.Max) : _text["music.tempo.free"];

    /// <summary>The keys ("—" first).</summary>
    public IReadOnlyList<ChoiceOption> Keys { get; }

    /// <summary>The chosen key.</summary>
    [ObservableProperty]
    public partial ChoiceOption? Key { get; set; }

    /// <summary>The voices ("—" first): the shown model's own when its documentation names them, otherwise the form's.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChoiceOption> Vocals { get; private set; }

    /// <summary>The chosen voice.</summary>
    [ObservableProperty]
    public partial ChoiceOption? Vocal { get; set; }

    /// <summary>The structures ("—" first).</summary>
    public IReadOnlyList<ChoiceOption> Structures { get; }

    /// <summary>The chosen structure.</summary>
    [ObservableProperty]
    public partial ChoiceOption? Structure { get; set; }

    /// <summary>The model reads the themes to focus on.</summary>
    public bool ShowThemes => _fields.HasFlag(MusicPromptField.Themes);

    /// <summary>The model reads the themes to leave out.</summary>
    public bool ShowExclusions => _fields.HasFlag(MusicPromptField.Exclusions);

    /// <summary>The model reads the genre.</summary>
    public bool ShowGenre => _fields.HasFlag(MusicPromptField.Genre);

    /// <summary>The model reads the moods.</summary>
    public bool ShowMood => _fields.HasFlag(MusicPromptField.Mood);

    /// <summary>The model reads the instruments.</summary>
    public bool ShowInstruments => _fields.HasFlag(MusicPromptField.Instruments);

    /// <summary>The model reads the tempo.</summary>
    public bool ShowTempo => _fields.HasFlag(MusicPromptField.Tempo);

    /// <summary>The model reads the key.</summary>
    public bool ShowKey => _fields.HasFlag(MusicPromptField.Key);

    /// <summary>The model reads the voice and the piece is to be sung ("Sözlü" on).</summary>
    public bool ShowVocal => _sung && _fields.HasFlag(MusicPromptField.Vocal);

    /// <summary>The model reads the structure.</summary>
    public bool ShowStructure => _fields.HasFlag(MusicPromptField.Structure);

    /// <summary>The model reads at least one detail field.</summary>
    public bool HasFields => _fields != MusicPromptField.None;

    /// <summary>Something is chosen that a model reads as words (a genre, a mood, an instrument or a theme).</summary>
    public bool HasWords => Word(Genre).Length > 0 || Moods.Any(m => m.On) || Instruments.Any(i => i.On) || OwnInstruments.Count > 0 || FocusThemes.Count > 0;

    /// <summary>Shows the fields of a model that reads <paramref name="fields"/>; <paramref name="sung"/>: the piece is to be sung (the voice).</summary>
    public void Show(MusicPromptField fields, bool sung)
    {
        _fields = fields;
        _sung = sung;
        foreach (var name in new[] { nameof(ShowThemes), nameof(ShowExclusions), nameof(ShowGenre), nameof(ShowMood), nameof(ShowInstruments), nameof(ShowTempo),
            nameof(ShowKey), nameof(ShowVocal), nameof(ShowStructure), nameof(HasFields) })
        {
            OnPropertyChanged(name);
        }
    }

    /// <summary>
    /// Offers the voices of a model that names its own (<paramref name="own"/>; empty = the form's list). The chosen voice stays when the new
    /// list has it, or a voice of the same text on screen ("Kadın sesi": the form's "female vocal" is SongGeneration's "female").
    /// </summary>
    public void ShowVocals(IReadOnlyList<IMusicWord> own)
    {
        ArgumentNullException.ThrowIfNull(own);
        var kept = Vocal is { Value.Length: > 0 } chosen ? chosen : null;
        Vocals = Options(own.Count > 0 ? own : _words.Vocals);
        var asked = _askedVocal.Length > 0 ? Vocals.FirstOrDefault(o => Same(o.Value, _askedVocal)) : null;
        if (asked is not null)
        {
            _askedVocal = string.Empty;
        }

        Vocal = asked ?? (kept is null ? null : Vocals.FirstOrDefault(o => Same(o.Value, kept.Value)) ?? Vocals.FirstOrDefault(o => o.Label == kept.Label)) ?? _none;
    }

    /// <summary><paramref name="form"/> with this part's values (every value: the model keeps only the fields it reads).</summary>
    public MusicPromptForm Fill(MusicPromptForm form)
    {
        ArgumentNullException.ThrowIfNull(form);
        var range = Range();
        return form with
        {
            Genre = Word(Genre),
            Subgenre = Word(Subgenre),
            Moods = [.. Moods.Where(m => m.On).Select(m => m.Word)],
            Instruments = [.. Instruments.Where(i => i.On).Select(i => i.Word).Concat(OwnInstruments.Select(i => i.Value))],
            FocusThemes = [.. FocusThemes.Select(t => t.Value)],
            ExcludedThemes = [.. ExcludedThemes.Select(t => t.Value)],
            Bpm = Bpm is { } bpm ? (int)Math.Clamp(bpm, MinBpm, MaxBpm) : null,
            GenreMinBpm = range?.Min ?? 0,
            GenreMaxBpm = range?.Max ?? 0,
            Key = Word(Key),
            Vocal = Word(Vocal),
            Structure = Word(Structure),
        };
    }

    /// <summary>Shows <paramref name="form"/>'s values (a word no list has: an own instrument, or nothing for a list of fixed words).</summary>
    public void Load(IMusicPromptForm form)
    {
        ArgumentNullException.ThrowIfNull(form);
        Genre = Pick(Genres, form.Genre);
        Subgenre = Pick(Subgenres, form.Subgenre);
        foreach (var mood in Moods)
        {
            mood.On = form.Moods.Contains(mood.Word, StringComparer.OrdinalIgnoreCase);
        }

        foreach (var instrument in Instruments)
        {
            instrument.On = form.Instruments.Contains(instrument.Word, StringComparer.OrdinalIgnoreCase);
        }

        Reset(OwnInstruments, form.Instruments.Where(i => !Instruments.Any(c => string.Equals(c.Word, i, StringComparison.OrdinalIgnoreCase))));
        Reset(FocusThemes, form.FocusThemes);
        Reset(ExcludedThemes, form.ExcludedThemes);
        Bpm = form.Bpm;
        Key = Pick(Keys, form.Key);
        Vocal = Pick(Vocals, form.Vocal);

        // The list shown may not be the one the form was made with yet (the model is shown after the form is read): asked again then.
        _askedVocal = form.Vocal.Trim().Length > 0 && Word(Vocal).Length == 0 ? form.Vocal.Trim() : string.Empty;
        Structure = Pick(Structures, form.Structure);
    }

    /// <summary>The texts the user wrote (focus themes, themes to leave out, own instruments), in that order, for a translation.</summary>
    public IReadOnlyList<string> FreeTexts() =>
        [.. FocusThemes.Select(t => t.Value), .. ExcludedThemes.Select(t => t.Value), .. OwnInstruments.Select(t => t.Value)];

    /// <summary>Puts <paramref name="texts"/> (in <see cref="FreeTexts"/>' order) in place of the user's texts.</summary>
    public void UseFreeTexts(IReadOnlyList<string> texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        var at = 0;
        foreach (var list in new[] { FocusThemes, ExcludedThemes, OwnInstruments })
        {
            var count = list.Count;
            Reset(list, texts.Skip(at).Take(count));
            at += count;
        }
    }

    /// <summary>Adds the written instrument.</summary>
    [RelayCommand]
    public void AddInstrument() => InstrumentEntry = Add(OwnInstruments, InstrumentEntry);

    /// <summary>Removes one of the user's own instruments.</summary>
    [RelayCommand]
    public void RemoveInstrument(ChoiceOption? item) => Remove(OwnInstruments, item);

    /// <summary>Adds the written theme to focus on.</summary>
    [RelayCommand]
    public void AddFocus() => FocusEntry = Add(FocusThemes, FocusEntry);

    /// <summary>Removes a theme to focus on.</summary>
    [RelayCommand]
    public void RemoveFocus(ChoiceOption? item) => Remove(FocusThemes, item);

    /// <summary>Adds the written theme to leave out.</summary>
    [RelayCommand]
    public void AddExcluded() => ExcludedEntry = Add(ExcludedThemes, ExcludedEntry);

    /// <summary>Removes a theme to leave out.</summary>
    [RelayCommand]
    public void RemoveExcluded(ChoiceOption? item) => Remove(ExcludedThemes, item);

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(Genre) or nameof(Subgenre) or nameof(Bpm) or nameof(Key) or nameof(Vocal) or nameof(Structure))
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    partial void OnGenreChanged(ChoiceOption? value)
    {
        // A new genre offers its own subgenres; the chosen one stays when the new genre has it too.
        var family = _words.Genres.FirstOrDefault(g => g.Word == Word(value));
        var kept = Word(Subgenre);
        Subgenres = family is null ? [_none] : [_none, .. family.Subgenres.Select(Option)];
        Subgenre = Pick(Subgenres, kept);
    }

    /// <summary>The usual tempo of the chosen subgenre, else of its genre; null without a genre.</summary>
    private (int Min, int Max)? Range()
    {
        var sub = _words.Genre(Word(Subgenre));
        if (sub is { MinBpm: > 0 })
        {
            return (sub.MinBpm, sub.MaxBpm);
        }

        return _words.Genre(Word(Genre)) is { MinBpm: > 0 } genre ? (genre.MinBpm, genre.MaxBpm) : null;
    }

    // A list's choice as the word a model reads (a list cleared by the screen while its items change gives null: nothing chosen).
    private static string Word(ChoiceOption? choice) => choice?.Value ?? string.Empty;

    private ChoiceOption Pick(IReadOnlyList<ChoiceOption> options, string word) => options.FirstOrDefault(o => Same(o.Value, word)) ?? _none;

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private List<ChoiceOption> Options(IEnumerable<IMusicWord> words) => [_none, .. words.Select(Option)];

    private ChoiceOption Option(IMusicWord word) => new(word.Word, Label(word));

    private MusicChipViewModel Chip(IMusicWord word) => new(word.Word, Label(word));

    private string Label(IMusicWord word) => word.TextKey.Length > 0 && _text.Has(word.TextKey) ? _text[word.TextKey] : word.Word;

    private static string Add(ObservableCollection<ChoiceOption> list, string entry)
    {
        var text = entry.Trim();
        if (text.Length > 0 && !list.Any(i => string.Equals(i.Value, text, StringComparison.OrdinalIgnoreCase)))
        {
            list.Add(new ChoiceOption(text, text));
        }

        return string.Empty;
    }

    private static void Remove(ObservableCollection<ChoiceOption> list, ChoiceOption? item)
    {
        if (item is not null)
        {
            list.Remove(item);
        }
    }

    private static void Reset(ObservableCollection<ChoiceOption> list, IEnumerable<string> items)
    {
        list.Clear();
        foreach (var item in items.Select(i => i.Trim()).Where(i => i.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            list.Add(new ChoiceOption(item, item));
        }
    }
}
