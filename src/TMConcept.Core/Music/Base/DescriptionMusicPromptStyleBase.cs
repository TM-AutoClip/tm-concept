using System.Globalization;

namespace TMConcept.Core.Music;

/// <summary>
/// A description (music 2): the user's words first, then the chosen fields as short English phrases separated by commas ("antik Mısır'da
/// disko, electronic, techno, mysterious, with darbuka and synthesizer, evoking ancient Egypt, about 120 BPM, in A minor, structure: slow
/// build to a climax"), and the instrumental note when the piece sings nothing. The phrases are built here once; each sealed style changes
/// only its own part (review of music 2: three layouts had been one class chosen by bool switches): where the tempo goes
/// (<see cref="Tempo"/>), whether the length is said (<see cref="Length"/>) and what is sent besides the text (<see cref="Finish"/>).
/// </summary>
public abstract class DescriptionMusicPromptStyleBase : MusicPromptStyleBase
{
    /// <inheritdoc />
    /// <remarks>The description's own words; a style that moves a part elsewhere says so in its own override.</remarks>
    public override string Layout => "one description of short phrases separated by commas (\"with\" before the instruments, the tempo and key in words: \"about 120 BPM\", \"in A minor\")";

    /// <inheritdoc />
    public sealed override IMusicPrompt Compose(IMusicPromptParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var phrases = new List<string> { parts.Prompt };
        phrases.AddRange(parts.Genres);
        phrases.AddRange(parts.Moods);
        phrases.Add(parts.Instruments.Count > 0 ? "with " + List(parts.Instruments) : string.Empty);
        phrases.Add(parts.Themes.Count > 0 ? "evoking " + List(parts.Themes) : string.Empty);
        phrases.Add(parts.Vocal);

        // A model that writes its own words is told their language (Lyria: "generates lyrics in the language of your prompt").
        phrases.Add(parts.Sung && parts.Lyrics.Length == 0 && parts.LyricsLanguage.Length > 0 ? "lyrics in " + LanguageName(parts.LyricsLanguage) : string.Empty);
        phrases.Add(Tempo(parts));
        phrases.Add(parts.Key.Length > 0 ? "in " + parts.Key : string.Empty);
        phrases.Add(parts.Structure.Length > 0 ? "structure: " + parts.Structure : string.Empty);
        phrases.Add(Length(parts));
        phrases.AddRange(parts.Exclusions.Select(e => "no " + e));
        phrases.Add(parts.Sung ? string.Empty : InstrumentalNote);
        return Finish(Cut(Join(", ", phrases)), parts);
    }

    /// <summary>The tempo in the text ("about 120 BPM", "100-130 BPM"); empty for a model that takes it in a field of its own.</summary>
    protected virtual string Tempo(IMusicPromptParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        return parts.Tempo;
    }

    /// <summary>The length in the text; empty for a model whose length is not asked in its prompt (the usual case).</summary>
    protected virtual string Length(IMusicPromptParts parts) => string.Empty;

    /// <summary>What the model gets: the text with the negative prompt and the words in their own fields (the usual case).</summary>
    protected virtual IMusicPrompt Finish(string text, IMusicPromptParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        return new MusicPrompt(text, parts.Negative, parts.Lyrics, parts.Sung) { LyricsLanguage = parts.Sung ? parts.LyricsLanguage : string.Empty };
    }

    /// <summary>A whole number of seconds as the text says it.</summary>
    protected static string Seconds(int seconds) => seconds.ToString(CultureInfo.InvariantCulture);

    // "a, b and c"
    private static string List(IReadOnlyList<string> items) =>
        items.Count == 1 ? items[0] : Join(", ", items.Take(items.Count - 1)) + " and " + items[^1];
}
