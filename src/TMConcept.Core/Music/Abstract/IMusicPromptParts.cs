namespace TMConcept.Core.Music;

/// <summary>
/// The form as a model takes it (music 2, made by <see cref="MusicModelBase.Compose"/> for its <see cref="IMusicPromptStyle"/>): only the
/// fields the model reads (<see cref="IMusicAbilities.Fields"/>), trimmed, the tempo worked out (the asked one or the genre's range), the
/// exclusions moved into the negative prompt of a model that has one, the words with the model's own tags. The style only lays them out.
/// </summary>
public interface IMusicPromptParts
{
    /// <summary>The free prompt.</summary>
    string Prompt { get; }

    /// <summary>The genre and the subgenre (in that order; empty ones left out).</summary>
    IReadOnlyList<string> Genres { get; }

    /// <summary>The moods.</summary>
    IReadOnlyList<string> Moods { get; }

    /// <summary>The instruments.</summary>
    IReadOnlyList<string> Instruments { get; }

    /// <summary>The themes to focus on.</summary>
    IReadOnlyList<string> Themes { get; }

    /// <summary>The themes to leave out, said in the text (empty when they went into the negative prompt).</summary>
    IReadOnlyList<string> Exclusions { get; }

    /// <summary>The tempo in words ("about 120 BPM", "100-130 BPM"; empty = none).</summary>
    string Tempo { get; }

    /// <summary>The tempo as a number (the asked one, else the middle of the genre's range; null = none).</summary>
    int? Bpm { get; }

    /// <summary>The key (empty = none).</summary>
    string Key { get; }

    /// <summary>
    /// The length the piece is asked for (seconds; the planned piece, review of music 2), for a model whose documentation reads its length in
    /// the prompt (Lyria 3.5); 0 = not said.
    /// </summary>
    int Seconds { get; }

    /// <summary>The voice (empty = none or not sung).</summary>
    string Vocal { get; }

    /// <summary>The structure (empty = the model's own).</summary>
    string Structure { get; }

    /// <summary>The negative prompt (empty = none).</summary>
    string Negative { get; }

    /// <summary>The piece sings.</summary>
    bool Sung { get; }

    /// <summary>The words with the model's own tags (empty = none).</summary>
    string Lyrics { get; }

    /// <summary>The language the words are sung in (ISO 639-1; empty = not said).</summary>
    string LyricsLanguage { get; }

    /// <summary>Nothing the model reads describes the piece (no prompt, no chosen word it reads, no words to sing).</summary>
    bool Empty { get; }
}
