namespace TMConcept.Core.Music;

/// <summary>
/// The music prompt form's values (music 2, <see cref="IMusicPromptForm"/>): a settings document of the Müzik üret page (its last form) and
/// what a piece is asked with. Every field is optional; a new form is instrumental and empty.
/// </summary>
public sealed record MusicPromptForm : IMusicPromptForm
{
    /// <inheritdoc />
    public string Prompt { get; init; } = string.Empty;

    /// <inheritdoc />
    public string Negative { get; init; } = string.Empty;

    /// <inheritdoc />
    public IReadOnlyList<string> FocusThemes { get; init; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> ExcludedThemes { get; init; } = [];

    /// <inheritdoc />
    public string Genre { get; init; } = string.Empty;

    /// <inheritdoc />
    public string Subgenre { get; init; } = string.Empty;

    /// <inheritdoc />
    public IReadOnlyList<string> Moods { get; init; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> Instruments { get; init; } = [];

    /// <inheritdoc />
    public int? Bpm { get; init; }

    /// <inheritdoc />
    public int GenreMinBpm { get; init; }

    /// <inheritdoc />
    public int GenreMaxBpm { get; init; }

    /// <inheritdoc />
    public string Key { get; init; } = string.Empty;

    /// <inheritdoc />
    public string Vocal { get; init; } = string.Empty;

    /// <inheritdoc />
    public string Structure { get; init; } = string.Empty;

    /// <inheritdoc />
    public bool Instrumental { get; init; } = true;

    /// <inheritdoc />
    public string Lyrics { get; init; } = string.Empty;

    /// <inheritdoc />
    public string LyricsLanguage { get; init; } = string.Empty;

    /// <summary>
    /// The values of <paramref name="form"/> as a stored form (whatever form a page hands in: the contracts carry the interface; review of music
    /// 2). The one copy of the fields: the page's last form and a profile's video music (music 3) are written from it.
    /// </summary>
    public static MusicPromptForm Of(IMusicPromptForm form)
    {
        ArgumentNullException.ThrowIfNull(form);
        return new()
        {
            Prompt = form.Prompt,
            Negative = form.Negative,
            FocusThemes = [.. form.FocusThemes],
            ExcludedThemes = [.. form.ExcludedThemes],
            Genre = form.Genre,
            Subgenre = form.Subgenre,
            Moods = [.. form.Moods],
            Instruments = [.. form.Instruments],
            Bpm = form.Bpm,
            GenreMinBpm = form.GenreMinBpm,
            GenreMaxBpm = form.GenreMaxBpm,
            Key = form.Key,
            Vocal = form.Vocal,
            Structure = form.Structure,
            Instrumental = form.Instrumental,
            Lyrics = form.Lyrics,
            LyricsLanguage = form.LyricsLanguage,
        };
    }
}
