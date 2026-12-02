using TMConcept.Core.Models;

namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="SpeechRequest"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ISpeechRequest
{
    /// <summary>See <see cref="SpeechRequest.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="SpeechRequest.Language"/>.</summary>
    string Language { get; }

    /// <summary>See <see cref="SpeechRequest.Voice"/>.</summary>
    string Voice { get; }

    /// <summary>See <see cref="SpeechRequest.Speed"/>.</summary>
    double Speed { get; }

    /// <summary>See <see cref="SpeechRequest.OutputWav"/>.</summary>
    string OutputWav { get; }

    /// <summary>See <see cref="SpeechRequest.Online"/>.</summary>
    ResolvedModel? Online { get; }

    /// <summary>See <see cref="SpeechRequest.Emotion"/>.</summary>
    string Emotion { get; }

    /// <summary>See <see cref="SpeechRequest.Instructions"/>.</summary>
    string Instructions { get; }
}
