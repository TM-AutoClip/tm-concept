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

    /// <summary>The section tags its words understand (<c>[verse]</c>, <c>[chorus]</c>…); empty = none.</summary>
    IReadOnlyList<string> LyricTags { get; }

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
}
