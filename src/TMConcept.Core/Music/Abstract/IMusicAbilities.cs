namespace TMConcept.Core.Music;

/// <summary>
/// What a music model can do (music 1, 2 Dec 2026; the read side of <see cref="MusicAbilities"/>), read from its official documentation and
/// declared in the model's own class: the screens show it, the length planner and the language note read it; nothing branches on a model's name.
/// </summary>
public interface IMusicAbilities
{
    /// <summary>It takes a negative prompt (what the piece must not have).</summary>
    bool NegativePrompt { get; }

    /// <summary>It sings words the user writes (what this version sends it).</summary>
    bool Lyrics { get; }

    /// <summary>
    /// The tags its words understand (<c>[verse]</c>, <c>[chorus]</c>, ACE-Step's <c>[whispered]</c>…; music 2: each with the app's key, so the
    /// words box offers them by their names on screen and turns a name into the model's own tag); empty = none documented.
    /// </summary>
    IReadOnlyList<IMusicLyricTag> LyricTags { get; }

    /// <summary>
    /// A bracketed tag that is not one of <see cref="LyricTags"/> is sent as written (music 2): the model reads its words as text (ACE-Step,
    /// Lyria, ElevenLabs, YuE2) and its documentation allows its own section names; false: such a tag is left out (SongGeneration's and
    /// YuE's fixed section list). Either way the words box flags it.
    /// </summary>
    bool KeepsUnknownTags { get; }

    /// <summary>The languages it sings (ISO 639-1); empty = any (an online model that writes in the prompt's language).</summary>
    IReadOnlyList<string> LyricLanguages { get; }

    /// <summary>It writes words itself when the user gives none and the piece is not instrumental (music 2, K11: Lyria, ElevenLabs).</summary>
    bool WritesLyrics { get; }

    /// <summary>
    /// The voices its documentation names, each the word it reads with the text on screen of the form's voice of the same text key (review of
    /// music 2: SongGeneration's README and YuE's tags give the gender as <c>female</c> / <c>male</c>, not "female vocal"); empty = the form's
    /// own voices (<see cref="IMusicPromptVocabulary.Vocals"/>), read as words.
    /// </summary>
    IReadOnlyList<IMusicWord> Vocals { get; }

    /// <summary>
    /// The negative prompt its documentation recommends (music 2; AudioLDM 2: "Low quality."), sent when the user writes none; empty = none.
    /// Only for a model with <see cref="NegativePrompt"/>.
    /// </summary>
    string RecommendedNegative { get; }

    /// <summary>The detail fields of the prompt form it reads (music 2; the form shows only these).</summary>
    MusicPromptField Fields { get; }

    /// <summary>The languages its prompt is understood in (ISO 639-1 codes: <c>en</c>, <c>tr</c>…); empty = any language.</summary>
    IReadOnlyList<string> PromptLanguages { get; }

    /// <summary>The longest piece one run makes (seconds).</summary>
    int MaxSeconds { get; }

    /// <summary>How its length comes about (the asked length, a fixed length, or the model's own).</summary>
    MusicLengthKind Length { get; }

    /// <summary>
    /// The shortest piece it makes (seconds), declared by the model: its fixed length for a fixed-length model (asked for whatever the length),
    /// the shortest its own length allows (DiffRhythm 1.2 Full: 96 s), otherwise 1 (<see cref="MusicAbilities.NoShortest"/>).
    /// </summary>
    int ShortestSeconds { get; }

    /// <summary>Its pieces may be joined into a longer one (false: a whole song per paid piece; a longer video loops it).</summary>
    bool JoinsPieces { get; }

    /// <summary>Whether the prompt is understood in the interface language <paramref name="language"/> (no limit = always).</summary>
    bool Understands(string language);

    /// <summary>
    /// Whether a piece sings (review of music 2: the one rule of the prompt, the length plan and the estimate, the page's and a video's alike):
    /// the model sings, the piece is not <paramref name="instrumental"/>, and there are <paramref name="words"/> to sing or the model writes its
    /// own (<see cref="WritesLyrics"/>). A sung piece is made once (one piece, never joined: words are not sung twice).
    /// </summary>
    bool Sings(bool instrumental, string words);
}
