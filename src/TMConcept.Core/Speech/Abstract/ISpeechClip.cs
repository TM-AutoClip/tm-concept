namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="SpeechClip"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISpeechClip
{
    /// <summary>See <see cref="SpeechClip.File"/>.</summary>
    string File { get; }

    /// <summary>See <see cref="SpeechClip.DurationMs"/>.</summary>
    long DurationMs { get; }

    /// <summary>See <see cref="SpeechClip.Characters"/>.</summary>
    int Characters { get; }

    /// <summary>See <see cref="SpeechClip.CostUsd"/>.</summary>
    decimal CostUsd { get; }

    /// <summary>See <see cref="SpeechClip.Engine"/>.</summary>
    string Engine { get; }

    /// <summary>Words the voice left out because its dictionary does not hold them (lowercase; empty for other voices).</summary>
    IReadOnlyList<string> SkippedWords { get; }

    /// <summary>
    /// The spoken parts of a clip joined with pauses (start in the clip, length, text), so the subtitles follow the voice and wait through a
    /// pause; empty for a clip spoken in one go (its text fills the whole clip).
    /// </summary>
    IReadOnlyList<SpeechSpan> Spans { get; }

    /// <summary>
    /// The words with their times in the clip, when the voice engine gives them itself (0.1.48: then the clip is not heard again by
    /// whisper.cpp); empty for every engine today.
    /// </summary>
    IReadOnlyList<Subtitles.RecognizedWord> Words { get; }
}
