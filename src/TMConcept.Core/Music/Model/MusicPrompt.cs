namespace TMConcept.Core.Music;

/// <summary>What a music model gets for a form (music 2, <see cref="IMusicPrompt"/>).</summary>
/// <param name="Text">The prompt text as sent.</param>
/// <param name="Negative">The negative prompt as sent (empty = none).</param>
/// <param name="Lyrics">The words to sing with the model's own tags (empty = none).</param>
/// <param name="Sung">The piece sings.</param>
public sealed record MusicPrompt(string Text, string Negative, string Lyrics, bool Sung) : IMusicPrompt
{
    /// <summary>Nothing to send: the form describes nothing the model reads (the page says so, the piece is refused).</summary>
    public static MusicPrompt Nothing { get; } = new(string.Empty, string.Empty, string.Empty, false);

    /// <inheritdoc />
    public bool LyricsInText { get; init; }

    /// <inheritdoc />
    public int? Bpm { get; init; }

    /// <inheritdoc />
    public string LyricsLanguage { get; init; } = string.Empty;
}
