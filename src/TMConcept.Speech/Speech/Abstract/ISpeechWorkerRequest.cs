namespace TMConcept.Speech.Speech;

/// <summary>One request to the speech worker: a scene to speak or texts to embed.</summary>
public interface ISpeechWorkerRequest
{
    /// <summary>The text to speak.</summary>
    string Text { get; }

    /// <summary>Its language.</summary>
    string Language { get; }

    /// <summary>The output file.</summary>
    string OutputWav { get; }

    /// <summary>The texts to embed (null: speak).</summary>
    IReadOnlyList<string>? Texts { get; }

    /// <summary>The voice sample (null: none).</summary>
    string? ReferenceWav { get; }
}
