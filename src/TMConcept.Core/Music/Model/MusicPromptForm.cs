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
}
