namespace TMConcept.Core.Music;

/// <summary>
/// What a music model gets for a form (music 2, 3 Dec 2026; <see cref="IMusicModel.Compose"/>): the prompt text exactly as sent (a sentence,
/// a tag list or a caption, with the words inside it for a model that reads them there), the negative prompt, the words in their own field,
/// the tempo in its own field and the words' language. The page shows exactly this as "Gönderilecek istem" and the piece is made with it.
/// </summary>
public interface IMusicPrompt
{
    /// <summary>The prompt text as sent.</summary>
    string Text { get; }

    /// <summary>The negative prompt as sent (empty = none; only a model that takes one).</summary>
    string Negative { get; }

    /// <summary>The words to sing with the model's own tags (empty = none).</summary>
    string Lyrics { get; }

    /// <summary>The words are inside <see cref="Text"/> (Lyria, ElevenLabs), not in a field of their own.</summary>
    bool LyricsInText { get; }

    /// <summary>The piece sings: the user's words, or words the model writes itself (<see cref="IMusicAbilities.WritesLyrics"/>).</summary>
    bool Sung { get; }

    /// <summary>The tempo in a field of its own (ACE-Step's plan, the app's composer); null = none or only in the text.</summary>
    int? Bpm { get; }

    /// <summary>The language the words are sung in (ISO 639-1; empty = not sent).</summary>
    string LyricsLanguage { get; }
}
