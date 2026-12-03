namespace TMConcept.Core.Music;

/// <summary>
/// What a music model can do (music 1, 2 Dec 2026), as its model class declares it from the model's official documentation (the table of
/// <c>Raporlar/gece-plani-1-aralik-concept</c>, section M).
/// </summary>
/// <param name="MaxSeconds">The longest piece one run makes (seconds).</param>
/// <param name="ShortestSeconds">
/// The shortest piece it makes (seconds), as the model declares it (review of music 1: never worked out from <paramref name="Length"/>, so
/// a new length kind does not silently get 1): its own length for a fixed-length model, DiffRhythm 1.2 Full's 96 s, otherwise
/// <see cref="NoShortest"/>.
/// </param>
/// <param name="Length">How its length comes about.</param>
/// <param name="PromptLanguages">The languages its prompt is understood in (ISO 639-1); empty = any.</param>
public sealed record MusicAbilities(int MaxSeconds, int ShortestSeconds, MusicLengthKind Length, IReadOnlyList<string> PromptLanguages) : IMusicAbilities
{
    /// <summary>The shortest piece of a model that makes any length it is asked (1 s: none of its own; a request asks at least <see cref="MusicGenerationRules.MinSeconds"/>).</summary>
    public const int NoShortest = 1;

    /// <summary>The prompt languages of a model that understands English only.</summary>
    public static IReadOnlyList<string> EnglishOnly { get; } = ["en"];

    /// <summary>No limit on the prompt's language.</summary>
    public static IReadOnlyList<string> AnyLanguage { get; } = [];

    /// <inheritdoc />
    public bool NegativePrompt { get; init; }

    /// <inheritdoc />
    public bool Lyrics { get; init; }

    /// <inheritdoc />
    public IReadOnlyList<string> LyricTags { get; init; } = [];

    /// <inheritdoc />
    public bool JoinsPieces { get; init; } = true;

    /// <inheritdoc />
    public bool Understands(string language)
    {
        ArgumentNullException.ThrowIfNull(language);
        return PromptLanguages.Count == 0 || PromptLanguages.Contains(language, StringComparer.OrdinalIgnoreCase);
    }
}
