namespace TMConcept.Core.Music;

/// <summary>
/// A caption with the tempo in a field of its own (review of music 2, split from the description): ACE-Step 1.5's tutorial keeps the BPM out
/// of the caption ("should not go in Caption"; rakkase's plan field <c>bpm</c>), and the app's composer reads the tempo as a number. The
/// number is the asked tempo or the middle of the genre's range (<see cref="IMusicPromptParts.Bpm"/>).
/// </summary>
public sealed class CaptionMusicPromptStyle : DescriptionMusicPromptStyleBase
{
    /// <inheritdoc />
    public override string Layout => "one caption of short phrases separated by commas (\"with\" before the instruments); the tempo goes in a number field of its own, never in the caption";

    /// <inheritdoc />
    protected override string Tempo(IMusicPromptParts parts) => string.Empty;

    /// <inheritdoc />
    protected override IMusicPrompt Finish(string text, IMusicPromptParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        return new MusicPrompt(text, parts.Negative, parts.Lyrics, parts.Sung)
        {
            Bpm = parts.Bpm,
            LyricsLanguage = parts.Sung ? parts.LyricsLanguage : string.Empty,
        };
    }
}
