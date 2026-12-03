namespace TMConcept.Core.Music;

/// <summary>
/// A tag list (music 2): the user's words, the voice (a sung piece), the genres, the moods, the instruments and the themes as tags joined by
/// <paramref name="separator"/> and closed by <paramref name="end"/> (SongGeneration's README: "Use Comma-Separated Tags, NOT Sentences",
/// <c>female, synth-pop, sweet, synthesizer, drum machine, bass.</c>; YuE's genre tags separated by spaces). What leads the tags is each
/// sealed style's own (<see cref="Lead"/>; review of music 2: it had been a bool switch). The words go in their own field; the tempo, key and
/// structure are not fields of these models.
/// </summary>
public abstract class TagListMusicPromptStyleBase(string separator, string end) : MusicPromptStyleBase
{
    /// <inheritdoc />
    public override string Layout => "a list of short tags (voice, genre, moods, instruments), not sentences; no tempo, key or structure";

    /// <inheritdoc />
    public sealed override IMusicPrompt Compose(IMusicPromptParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var tags = new List<string> { Lead(parts), parts.Prompt.TrimEnd('.', ' '), parts.Vocal };
        tags.AddRange(parts.Genres);
        tags.AddRange(parts.Moods);
        tags.AddRange(parts.Instruments);
        tags.AddRange(parts.Themes);
        var text = Join(separator, tags);
        return new MusicPrompt(Cut(text.Length > 0 ? text + end : text), parts.Negative, parts.Lyrics, parts.Sung)
        {
            LyricsLanguage = parts.Sung ? parts.LyricsLanguage : string.Empty,
        };
    }

    /// <summary>The tag before the user's words; empty = none (the usual case).</summary>
    protected virtual string Lead(IMusicPromptParts parts) => string.Empty;
}
