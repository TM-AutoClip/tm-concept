namespace TMConcept.Core.Music;

/// <summary>
/// A song description with the user's words inside the prompt (review of music 2, split from the description): the layout of Lyria's prompt
/// guide (aistudio.google.com's music generation page, read again on 3 Dec 2026: "Create a dreamy indie pop song with the following lyrics:"
/// and then the sections on their own lines; music 2 had sent a "Lyrics:" line, which the page shows only in code printing the answer).
/// ElevenLabs reads the user's words in its prompt too; its best practices give no layout of their own, so it gets the same one (our choice).
/// The words are added after the text is cut: they have their own limit.
/// </summary>
public abstract class SongMusicPromptStyleBase : DescriptionMusicPromptStyleBase
{
    /// <summary>What leads the words inside the prompt (Lyria's guide).</summary>
    public const string LyricsLead = ", with the following lyrics:\n";

    /// <inheritdoc />
    public override string Layout => "one song description of short phrases separated by commas; words to sing follow it inside the same prompt";

    /// <inheritdoc />
    protected sealed override IMusicPrompt Finish(string text, IMusicPromptParts parts)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(parts);
        var inText = parts.Lyrics.Length > 0;
        return new MusicPrompt(inText ? text + LyricsLead + parts.Lyrics : text, parts.Negative, parts.Lyrics, parts.Sung)
        {
            LyricsInText = inText,
            LyricsLanguage = parts.Sung ? parts.LyricsLanguage : string.Empty,
        };
    }
}
