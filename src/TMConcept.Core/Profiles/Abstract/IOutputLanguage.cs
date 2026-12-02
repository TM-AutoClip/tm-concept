using System.Globalization;

namespace TMConcept.Core.Profiles;

/// <summary>The read side of <see cref="OutputLanguage"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IOutputLanguage
{
    /// <summary>ISO 639-1 code ("de"); also what the voices are told.</summary>
    string Code { get; }

    /// <summary>The language's own name ("Deutsch").</summary>
    string Native { get; }

    /// <summary>Its name in Turkish ("Almanca").</summary>
    string Turkish { get; }

    /// <summary>Its name in English ("German"); the prompts name the output language with it.</summary>
    string English { get; }

    /// <summary>Narration words per second.</summary>
    double WordsPerSecond { get; }

    /// <summary>Characters per narration word, the space included.</summary>
    double CharactersPerWord { get; }

    /// <summary>Characters per token of a chat model (newer tokenizers split non-English text into more tokens).</summary>
    double CharactersPerToken { get; }

    /// <summary>Embedding tokens of a title and summary compared with English.</summary>
    double EmbeddingTokenFactor { get; }

    /// <summary>The word of a series part in titles ("Teil" in "… — Teil 3").</summary>
    string PartWord { get; }

    /// <summary>Filler words the word duplicate check leaves out, folded (lower case, without diacritics).</summary>
    IReadOnlyList<string> StopWords { get; }

    /// <summary>The sentence the "Listen" button speaks.</summary>
    string Sample { get; }

    /// <summary>The engine code of the local voice suggested first for the language.</summary>
    string VoiceEngine { get; }

    /// <summary>The catalog key of the suggested local voice (<c>local/kokoro</c>).</summary>
    string VoiceModel { get; }

    /// <summary>The culture of the language (its upper and lower case: Turkish "I" / "ı" and "İ" / "i").</summary>
    CultureInfo Culture { get; }

    /// <summary>The language of the model prompts for this output language: Turkish for Turkish videos, English for every other one.</summary>
    string PromptLanguage { get; }
}
