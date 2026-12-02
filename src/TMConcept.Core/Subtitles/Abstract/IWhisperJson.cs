using System.Text.Json;

namespace TMConcept.Core.Subtitles;

/// <summary>The contract of <see cref="WhisperJson"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IWhisperJson
{
    /// <summary>The heard words of <paramref name="json"/>, in order; throws <see cref="FormatException"/> when it is not whisper-cli's JSON.</summary>
    IReadOnlyList<RecognizedWord> Words(string json);
}
