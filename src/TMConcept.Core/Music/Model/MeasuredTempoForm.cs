namespace TMConcept.Core.Music;

/// <summary>
/// A form whose tempo is a reference sound's (review of music 2): the measured tempo stands for the tempo box and the genre's range (the page
/// closes the box while a reference sound is chosen; the form as written keeps the box's value). <paramref name="Bpm"/> null = not measured
/// (yet, or the sound has no beat): no tempo at all. The page's preview is composed with it before the sound is measured and the piece with
/// the measured tempo, so the two differ only by the tempo the page announces ("referans sesten ölçülüp eklenir").
/// </summary>
/// <param name="Form">The form as written.</param>
/// <param name="Bpm">The measured tempo; null = none.</param>
public sealed record MeasuredTempoForm(IMusicPromptForm Form, int? Bpm) : IMusicPromptForm
{
    /// <inheritdoc />
    public string Prompt => Form.Prompt;

    /// <inheritdoc />
    public string Negative => Form.Negative;

    /// <inheritdoc />
    public IReadOnlyList<string> FocusThemes => Form.FocusThemes;

    /// <inheritdoc />
    public IReadOnlyList<string> ExcludedThemes => Form.ExcludedThemes;

    /// <inheritdoc />
    public string Genre => Form.Genre;

    /// <inheritdoc />
    public string Subgenre => Form.Subgenre;

    /// <inheritdoc />
    public IReadOnlyList<string> Moods => Form.Moods;

    /// <inheritdoc />
    public IReadOnlyList<string> Instruments => Form.Instruments;

    /// <inheritdoc />
    /// <remarks>The measured tempo, never the genre's range: the reference sound decides.</remarks>
    public int GenreMinBpm => 0;

    /// <inheritdoc />
    /// <remarks>The measured tempo, never the genre's range: the reference sound decides.</remarks>
    public int GenreMaxBpm => 0;

    /// <inheritdoc />
    public string Key => Form.Key;

    /// <inheritdoc />
    public string Vocal => Form.Vocal;

    /// <inheritdoc />
    public string Structure => Form.Structure;

    /// <inheritdoc />
    public bool Instrumental => Form.Instrumental;

    /// <inheritdoc />
    public string Lyrics => Form.Lyrics;

    /// <inheritdoc />
    public string LyricsLanguage => Form.LyricsLanguage;
}
