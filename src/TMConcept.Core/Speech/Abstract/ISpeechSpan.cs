namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="SpeechSpan"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISpeechSpan
{
    /// <summary>See <see cref="SpeechSpan.StartMs"/>.</summary>
    long StartMs { get; }

    /// <summary>See <see cref="SpeechSpan.DurationMs"/>.</summary>
    long DurationMs { get; }

    /// <summary>See <see cref="SpeechSpan.Text"/>.</summary>
    string Text { get; }
}
