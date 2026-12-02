namespace TMConcept.Providers.Speech;

/// <summary>
/// Puts an online voice's audio into the clip file (0.1.35; 0.1.83: a service, before a static class): a WAV answer as it is, raw 16-bit
/// little-endian mono PCM as a WAV at the given rate; anything else (an error page, JSON) is refused with a <c>SpeechException</c>.
/// </summary>
public interface ISpeechAudioWriter
{
    /// <summary>Writes <paramref name="audio"/> to <paramref name="path"/> and checks that the file reads as a WAV.</summary>
    Task WriteAsync(string path, byte[] audio, int pcmRate, CancellationToken cancellationToken);
}
