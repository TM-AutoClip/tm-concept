using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TMConcept.Core.Music;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The words box of the music prompt form (music 2, 3 Dec 2026; TODO "Müzik üretimi detaylı istem" (1): "yer tutucular bulunur, eklenebilir
/// ve görünür, Suno'daki gibi"): the chosen model's tags as buttons that put the tag at the cursor by its name on screen (<c>[koro]</c>,
/// <c>[yükselerek]</c>), the words coloured under the box (a tag the model knows, a tag it does not know in red, read by
/// <see cref="IMusicLyricsReader"/> exactly as the piece is made), a note naming the unknown tags (sent as written or left out, as the model
/// declares) and the language the words are sung in (the model's own list). Any change raises <see cref="Changed"/>.
/// </summary>
public sealed partial class MusicLyricsViewModel : ViewModelBase
{
    // Without a model nothing is known: every tag reads as unknown, kept as written (no note is shown).
    private static readonly MusicAbilities NoModel = new(1, 1, MusicLengthKind.Asked, MusicAbilities.AnyLanguage) { KeepsUnknownTags = true };

    private readonly IMusicLyricsReader _reader;
    private readonly IAppText _text;
    private IMusicAbilities? _abilities;

    // The language a loaded form asked for, until a shown model sings it (review of music 2: the page reads its last form while the model's
    // list may still be empty, and the saved language was lost); a language the user picks replaces it.
    private string _askedLanguage = string.Empty;
    private bool _choosing;

    /// <summary>Creates the empty box (<see cref="Show"/> gives it a model).</summary>
    public MusicLyricsViewModel(IMusicLyricsReader reader, IAppText text)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(text);
        _reader = reader;
        _text = text;
        Languages = [];
    }

    /// <summary>The words, the tags or their language changed.</summary>
    public event EventHandler? Changed;

    /// <summary>The words as written.</summary>
    [ObservableProperty]
    public partial string Lyrics { get; set; } = string.Empty;

    /// <summary>The cursor's place in the words (where a tag button puts its tag).</summary>
    [ObservableProperty]
    public partial int Caret { get; set; }

    /// <summary>The most characters of a song's words.</summary>
    public int MaxCharacters => MusicGenerationRules.MaxLyricsCharacters;

    /// <summary>The chosen model's tags by their names on screen.</summary>
    public ObservableCollection<MusicTagOption> Tags { get; } = [];

    /// <summary>The model has tags to offer.</summary>
    [ObservableProperty]
    public partial bool HasTags { get; private set; }

    /// <summary>The words coloured, a line each.</summary>
    public ObservableCollection<MusicLyricsLine> Lines { get; } = [];

    /// <summary>The tags the model does not know and what happens to them (empty when there are none).</summary>
    [ObservableProperty]
    public partial string UnknownNote { get; private set; } = string.Empty;

    /// <summary>The languages the model sings (empty: any; the list is hidden).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<ChoiceOption> Languages { get; private set; }

    /// <summary>The language the words are sung in.</summary>
    [ObservableProperty]
    public partial ChoiceOption? Language { get; set; }

    /// <summary>The model sings a list of languages (the choice is shown).</summary>
    public bool HasLanguages => Languages.Count > 0;

    /// <summary>The names of the tags in the interface's language (<c>music.ltag.&lt;key&gt;</c>, several separated by "|").</summary>
    public IMusicTagNames Names { get; private set; } = MusicTagNames.None;

    /// <summary>
    /// The same names as data (tag key → its names on screen; music 3: kept with a profile's video music, so the video reads the words as this
    /// box read them).
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> NameLists { get; private set; } = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>
    /// Shows the tags and languages of a model of <paramref name="abilities"/> (null = none chosen): the language a loaded form asked for when
    /// the model sings it, else the chosen language when the model sings it, otherwise the interface's language when it does, otherwise its
    /// first one.
    /// </summary>
    public void Show(IMusicAbilities? abilities)
    {
        _abilities = abilities;
        var tags = abilities?.LyricTags ?? [];
        NameLists = tags.GroupBy(t => t.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => NamesOf(g.Key), StringComparer.Ordinal);
        Names = new MusicTagNames(NameLists);
        Tags.Clear();
        foreach (var tag in tags)
        {
            Tags.Add(new MusicTagOption("[" + NamesOf(tag.Key).FirstOrDefault(tag.Inner) + "]", tag.Written));
        }

        HasTags = Tags.Count > 0;
        var kept = Language?.Value;
        _choosing = true;
        try
        {
            Languages = [.. (abilities?.LyricLanguages ?? []).Select(c => new ChoiceOption(c, _text.Has("music.language." + c) ? _text["music.language." + c] : c))];
            OnPropertyChanged(nameof(HasLanguages));
            var asked = Languages.FirstOrDefault(l => l.Value == _askedLanguage);
            if (asked is not null)
            {
                _askedLanguage = string.Empty;
            }

            Language = asked ?? Languages.FirstOrDefault(l => l.Value == kept) ?? Languages.FirstOrDefault(l => l.Value == _text.Language) ?? Languages.FirstOrDefault();
        }
        finally
        {
            _choosing = false;
        }

        Read();
    }

    /// <summary>The language code the words are sung in (empty when the model sings any: the interface's language is sent).</summary>
    public string LanguageCode => Language?.Value ?? _text.Language;

    /// <summary>
    /// Shows <paramref name="lyrics"/> and asks for <paramref name="language"/>: chosen now when the shown model sings it, otherwise kept and
    /// chosen when a shown model does (the page's last form may be read before its model is shown).
    /// </summary>
    public void Load(string lyrics, string language)
    {
        ArgumentNullException.ThrowIfNull(lyrics);
        ArgumentNullException.ThrowIfNull(language);
        Lyrics = lyrics;
        var asked = Languages.FirstOrDefault(l => l.Value == language);
        _askedLanguage = asked is null ? language : string.Empty;
        if (asked is not null)
        {
            _choosing = true;
            try
            {
                Language = asked;
            }
            finally
            {
                _choosing = false;
            }
        }
    }

    /// <summary>Puts <paramref name="tag"/> at the cursor on a line of its own and moves the cursor after it.</summary>
    [RelayCommand]
    public void Insert(MusicTagOption? tag)
    {
        if (tag is null)
        {
            return;
        }

        var at = Math.Clamp(Caret, 0, Lyrics.Length);
        var before = at > 0 && Lyrics[at - 1] != '\n' ? "\n" : string.Empty;
        var after = at < Lyrics.Length && Lyrics[at] == '\n' ? string.Empty : "\n";
        var text = before + tag.Insert + after;
        Lyrics = Lyrics.Insert(at, text);
        Caret = at + text.Length;
    }

    partial void OnLyricsChanged(string value) => Read();

    partial void OnLanguageChanged(ChoiceOption? value)
    {
        // The user's own choice replaces what a loaded form asked for.
        if (!_choosing)
        {
            _askedLanguage = string.Empty;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Reads the words for the shown model: the coloured lines and the note of unknown tags.</summary>
    private void Read()
    {
        var abilities = _abilities ?? NoModel;
        var tokens = _reader.Read(Lyrics, abilities, Names);
        Lines.Clear();
        var line = new List<MusicLyricsPiece>();
        foreach (var token in tokens)
        {
            var parts = token.Text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
            for (var i = 0; i < parts.Length; i++)
            {
                if (i > 0)
                {
                    Lines.Add(new MusicLyricsLine(line));
                    line = [];
                }

                if (parts[i].Length > 0)
                {
                    line.Add(new MusicLyricsPiece(parts[i], token.Kind == MusicLyricTokenKind.Tag, token.Kind == MusicLyricTokenKind.Unknown));
                }
            }
        }

        Lines.Add(new MusicLyricsLine(line));
        var unknown = tokens.Where(t => t.Kind == MusicLyricTokenKind.Unknown).Select(t => t.Text).Distinct(StringComparer.Ordinal).ToList();
        UnknownNote = unknown.Count == 0 || _abilities is null ? string.Empty
            : _text.Format(abilities.KeepsUnknownTags ? "music.lyrics.unknown.kept" : "music.lyrics.unknown.dropped", string.Join(' ', unknown));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private IReadOnlyList<string> NamesOf(string key)
    {
        var textKey = "music.ltag." + key;
        return _text.Has(textKey) ? [.. _text[textKey].Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)] : [];
    }
}
