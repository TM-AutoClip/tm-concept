namespace TMConcept.Speech.Speech;

/// <summary>Kokoro's English dictionary.</summary>
internal interface IKokoroLexicon
{
    /// <summary>The number of words.</summary>
    int Count { get; }

    /// <summary>Whether the dictionary knows <paramref name="word"/>.</summary>
    bool Contains(string word);

    /// <summary>The text with the words the dictionary does not know left out.</summary>
    string Prepare(string text, out IReadOnlyList<string> unknown);
}
