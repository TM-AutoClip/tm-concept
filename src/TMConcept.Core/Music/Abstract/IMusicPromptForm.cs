namespace TMConcept.Core.Music;

/// <summary>
/// What the user asks of a piece on the music prompt form (music 2, 3 Dec 2026; TODO "Müzik üretimi detaylı istem" (1), report
/// <c>concept-sahne-muzik-plani</c> §5): the free prompt, the detail fields (as the English words a model reads: the form's lists give each
/// word with its text on screen) and the words to sing. The chosen model's <see cref="IMusicModel.Compose"/> turns it into what the model
/// gets; a field the model does not take is not shown and not used (<see cref="IMusicAbilities.Fields"/>). The Müzik üret page keeps its last
/// form (a settings document); the video page uses the same form from music 3.
/// </summary>
public interface IMusicPromptForm
{
    /// <summary>The free prompt ("antik Mısır'da disko").</summary>
    string Prompt { get; }

    /// <summary>The negative prompt as written (empty = the model's recommended one, <see cref="IMusicAbilities.RecommendedNegative"/>).</summary>
    string Negative { get; }

    /// <summary>Themes to focus on.</summary>
    IReadOnlyList<string> FocusThemes { get; }

    /// <summary>Themes to leave out.</summary>
    IReadOnlyList<string> ExcludedThemes { get; }

    /// <summary>The genre's word (empty = none).</summary>
    string Genre { get; }

    /// <summary>The subgenre's word (empty = none; mixed with the genre).</summary>
    string Subgenre { get; }

    /// <summary>The moods' words.</summary>
    IReadOnlyList<string> Moods { get; }

    /// <summary>The instruments' words (the list's English words or the user's own).</summary>
    IReadOnlyList<string> Instruments { get; }

    /// <summary>The tempo asked (beats per minute; null = the genre's range, <see cref="GenreMinBpm"/>–<see cref="GenreMaxBpm"/>, or none).</summary>
    int? Bpm { get; }

    /// <summary>The slowest tempo of the chosen genre (0 = no genre range).</summary>
    int GenreMinBpm { get; }

    /// <summary>The fastest tempo of the chosen genre (0 = no genre range).</summary>
    int GenreMaxBpm { get; }

    /// <summary>The key ("A minor"; empty = none).</summary>
    string Key { get; }

    /// <summary>The voice's words ("female vocal"; empty = none; only a sung piece).</summary>
    string Vocal { get; }

    /// <summary>The structure's words ("intro, verse, chorus, outro"; empty = the model's own).</summary>
    string Structure { get; }

    /// <summary>Without words (the default: a piece lies under a narration).</summary>
    bool Instrumental { get; }

    /// <summary>The words to sing as written, with tags in the model's form or by their names on screen (<c>[koro]</c>).</summary>
    string Lyrics { get; }

    /// <summary>The language the words are sung in (ISO 639-1; empty = not said).</summary>
    string LyricsLanguage { get; }
}
