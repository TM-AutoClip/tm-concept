using TMConcept.Core.Speech;

namespace TMConcept.Providers.Speech;

/// <summary>
/// The online voices' answers: a WAV answer is written as it is, raw 16-bit little-endian mono PCM (Gemini's older models, ElevenLabs'
/// pcm_24000) becomes a WAV at the given rate; an answer that starts like text (JSON, HTML) is no audio.
/// </summary>
public sealed class SpeechAudioWriter(IWaveFile waves) : SpeechAudioWriterBase(waves)
{
    /// <summary>Whether <paramref name="audio"/> starts like a WAV file (RIFF … WAVE).</summary>
    public static bool IsWave(ReadOnlySpan<byte> audio) =>
        audio.Length > 12 && audio[..4].SequenceEqual("RIFF"u8) && audio.Slice(8, 4).SequenceEqual("WAVE"u8);

    /// <inheritdoc />
    protected override async Task WriteClipAsync(string path, byte[] audio, int pcmRate, CancellationToken cancellationToken)
    {
        if (IsWave(audio))
        {
            await File.WriteAllBytesAsync(path, audio, cancellationToken).ConfigureAwait(false);
        }
        else if (audio.Length >= 2 && audio.Length % 2 == 0 && !LooksLikeText(audio))
        {
            var samples = new float[audio.Length / 2];
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = BitConverter.ToInt16(audio, i * 2) / 32768f;
            }

            Waves.WritePcm16(path, samples, pcmRate);
        }
        else
        {
            throw new SpeechException("The provider did not return audio.") { Code = "engine" };
        }
    }

    private static bool LooksLikeText(byte[] audio) => audio[0] is (byte)'{' or (byte)'[' or (byte)'<';
}
