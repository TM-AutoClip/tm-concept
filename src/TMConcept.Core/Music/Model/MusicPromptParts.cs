namespace TMConcept.Core.Music;

/// <summary>The form as a model takes it (music 2, <see cref="IMusicPromptParts"/>).</summary>
/// <param name="Prompt">The free prompt.</param>
public sealed record MusicPromptParts(string Prompt) : IMusicPromptParts
{
    /// <inheritdoc />
    public IReadOnlyList<string> Genres { get; init; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> Moods { get; init; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> Instruments { get; init; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> Themes { get; init; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> Exclusions { get; init; } = [];

    /// <inheritdoc />
    public string Tempo { get; init; } = string.Empty;

    /// <inheritdoc />
    public int? Bpm { get; init; }

    /// <inheritdoc />
    public string Key { get; init; } = string.Empty;

    /// <inheritdoc />
    public int Seconds { get; init; }

    /// <inheritdoc />
    public string Vocal { get; init; } = string.Empty;

    /// <inheritdoc />
    public string Structure { get; init; } = string.Empty;

    /// <inheritdoc />
    public string Negative { get; init; } = string.Empty;

    /// <inheritdoc />
    public bool Sung { get; init; }

    /// <inheritdoc />
    public string Lyrics { get; init; } = string.Empty;

    /// <inheritdoc />
    public string LyricsLanguage { get; init; } = string.Empty;

    /// <inheritdoc />
    public bool Empty => Prompt.Length == 0 && Genres.Count == 0 && Moods.Count == 0 && Instruments.Count == 0 && Themes.Count == 0 && Lyrics.Length == 0;
}
