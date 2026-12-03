using System.Globalization;
using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// The common part of every music model (music 1, 2 Dec 2026): the catalog entry (<see cref="ModelBase"/>), the settings list and its
/// arguments. A model's own sealed class says what it can do (<see cref="Abilities"/>) and declares its settings in <see cref="Declare"/> with
/// the protected helpers <see cref="Number"/>, <see cref="Choice"/> and <see cref="Toggle"/> (in the order shown); nothing outside the class
/// knows them. Keys are unique within a model (a duplicate is an error at once). Music 2 (3 Dec 2026): <see cref="Compose"/> keeps only the
/// fields the model reads (<see cref="IMusicAbilities.Fields"/>), works out the tempo, the negative prompt and the words in one place and
/// hands the parts to the prompt layout the model's class chooses (<see cref="PromptStyle"/>). The words are read by the reader the caller
/// passes (review of music 2: the one the words box colours them with, from the container; no reader of its own).
/// </summary>
public abstract class MusicModelBase(CatalogModel catalog) : ModelBase(catalog), IMusicModel
{
    private readonly Lock _gate = new();
    private List<IMusicSetting>? _declaring;
    private IReadOnlyList<IMusicSetting>? _settings;

    /// <inheritdoc />
    public abstract IMusicAbilities Abilities { get; }

    /// <inheritdoc />
    public IReadOnlyList<IMusicSetting> Settings
    {
        get
        {
            if (_settings is { } made)
            {
                return made;
            }

            // Declared once, under a lock: a list is published only when the model's Declare has added every setting.
            lock (_gate)
            {
                if (_settings is null)
                {
                    _declaring = [];
                    Declare();
                    if (_declaring.Select(s => s.Key).Distinct(StringComparer.Ordinal).Count() != _declaring.Count)
                    {
                        throw new InvalidOperationException(Key + " declares a setting key twice.");
                    }

                    _settings = _declaring;
                    _declaring = null;
                }

                return _settings;
            }
        }
    }

    /// <inheritdoc />
    public string PromptLayout => PromptStyle.Layout;

    /// <inheritdoc />
    public IReadOnlyList<string> Arguments(IMusicSettingValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return [.. Settings.SelectMany(s => s.Arguments(values.Of(s)))];
    }

    /// <inheritdoc />
    public IMusicPrompt Compose(IMusicPromptForm form, IMusicTagNames names, int seconds, IMusicLyricsReader reader)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(reader);
        var abilities = Abilities;
        var fields = abilities.Fields;
        var lyrics = abilities.Lyrics && !form.Instrumental ? Words(form.Lyrics, abilities, names, reader) : string.Empty;

        // The words as the model gets them decide it (a tag the model drops can leave none); the producer plans with the same rule.
        var sung = abilities.Sings(form.Instrumental, lyrics);
        var exclusions = fields.HasFlag(MusicPromptField.Exclusions) ? Items(form.ExcludedThemes) : [];

        // The themes to leave out go into the negative prompt of a model that has one, otherwise into the text (only a model that follows them).
        var negative = abilities.NegativePrompt
            ? string.Join(", ", new[] { form.Negative.Trim().Length > 0 ? form.Negative.Trim() : abilities.RecommendedNegative }.Concat(exclusions).Where(t => t.Length > 0))
            : string.Empty;
        var (tempo, bpm) = fields.HasFlag(MusicPromptField.Tempo) ? Tempo(form) : (string.Empty, null);
        var parts = new MusicPromptParts(form.Prompt.Trim())
        {
            Genres = fields.HasFlag(MusicPromptField.Genre) ? Items([form.Genre, form.Subgenre]) : [],
            Moods = fields.HasFlag(MusicPromptField.Mood) ? Items(form.Moods) : [],
            Instruments = fields.HasFlag(MusicPromptField.Instruments) ? Items(form.Instruments) : [],
            Themes = fields.HasFlag(MusicPromptField.Themes) ? Items(form.FocusThemes) : [],
            Exclusions = abilities.NegativePrompt ? [] : exclusions,
            Tempo = tempo,
            Bpm = bpm,
            Key = fields.HasFlag(MusicPromptField.Key) ? form.Key.Trim() : string.Empty,
            Vocal = sung && fields.HasFlag(MusicPromptField.Vocal) ? form.Vocal.Trim() : string.Empty,
            Structure = fields.HasFlag(MusicPromptField.Structure) ? form.Structure.Trim() : string.Empty,
            Negative = negative,
            Sung = sung,
            Lyrics = sung ? lyrics : string.Empty,
            LyricsLanguage = sung ? Language(form.LyricsLanguage, abilities) : string.Empty,
            Seconds = Math.Max(0, seconds),
        };

        // Nothing the model reads describes the piece (a detail it does not read, an instrumental note alone): nothing is sent.
        return parts.Empty ? MusicPrompt.Nothing : PromptStyle.Compose(parts);
    }

    /// <summary>How the model wants its prompt laid out (music 2; chosen in its own sealed class).</summary>
    protected abstract IMusicPromptStyle PromptStyle { get; }

    /// <summary>Declares the model's settings with the helpers below (nothing for a model without settings).</summary>
    protected abstract void Declare();

    /// <summary>Declares a number setting (<paramref name="decimals"/> 0 = a whole number).</summary>
    protected void Number(string key, string textKey, double min, double max, double step, int decimals, double recommended, string unit = "") =>
        Add(new NumberMusicSetting(key, textKey, min, max, step, decimals, recommended, unit));

    /// <summary>Declares a setting with a fixed list of values.</summary>
    protected void Choice(string key, string textKey, string recommended, params MusicSettingOption[] options) =>
        Add(new ChoiceMusicSetting(key, textKey, recommended, options));

    /// <summary>Declares an on/off setting.</summary>
    protected void Toggle(string key, string textKey, bool recommended) => Add(new ToggleMusicSetting(key, textKey, recommended));

    /// <summary>
    /// The tempo of <paramref name="form"/> in words and as a number: the asked one ("about 120 BPM", the words the app sent before music 2),
    /// else the genre's range ("100-130 BPM", its middle as the number), else none.
    /// </summary>
    private static (string Words, int? Bpm) Tempo(IMusicPromptForm form)
    {
        if (form.Bpm is { } asked && asked > 0)
        {
            return (string.Create(CultureInfo.InvariantCulture, $"about {asked} BPM"), asked);
        }

        return form.GenreMinBpm > 0 && form.GenreMaxBpm >= form.GenreMinBpm
            ? (string.Create(CultureInfo.InvariantCulture, $"{form.GenreMinBpm}-{form.GenreMaxBpm} BPM"), (form.GenreMinBpm + form.GenreMaxBpm) / 2)
            : (string.Empty, null);
    }

    /// <summary>The words with the model's own tags, cut to <see cref="MusicGenerationRules.MaxLyricsCharacters"/>.</summary>
    private static string Words(string lyrics, IMusicAbilities abilities, IMusicTagNames names, IMusicLyricsReader reader)
    {
        var written = reader.Written(reader.Read(lyrics, abilities, names));
        return written.Length > MusicGenerationRules.MaxLyricsCharacters ? written[..MusicGenerationRules.MaxLyricsCharacters].TrimEnd() : written;
    }

    /// <summary>The language the words are sung in: the asked one when the model sings it (or sings any), else the model's first one.</summary>
    private static string Language(string asked, IMusicAbilities abilities)
    {
        var code = asked.Trim();
        return abilities.LyricLanguages.Count == 0 || abilities.LyricLanguages.Contains(code, StringComparer.OrdinalIgnoreCase)
            ? code
            : abilities.LyricLanguages[0];
    }

    private static List<string> Items(IEnumerable<string> items) =>
        [.. items.Select(i => i.Trim()).Where(i => i.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase)];

    private void Add(IMusicSetting setting) =>
        (_declaring ?? throw new InvalidOperationException("Settings are declared only in Declare.")).Add(setting);
}
