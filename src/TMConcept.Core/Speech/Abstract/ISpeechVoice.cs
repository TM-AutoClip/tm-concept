namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="SpeechVoice"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISpeechVoice
{
    /// <summary>See <see cref="SpeechVoice.Id"/>.</summary>
    string Id { get; }

    /// <summary>See <see cref="SpeechVoice.Label"/>.</summary>
    string Label { get; }
}
