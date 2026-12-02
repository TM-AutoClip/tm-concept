namespace TMConcept.Core.Speech;

/// <summary>The contract of <see cref="WaveFile"/>: reads and writes the WAV files of the narration.</summary>
public interface IWaveFile
{
    /// <summary>Writes <paramref name="samples"/> (mono, in [-1, 1]) as a 16-bit PCM file.</summary>
    void WritePcm16(string path, ReadOnlySpan<float> samples, int sampleRate);

    /// <summary>Joins WAV files of one format with silences between them into <paramref name="output"/>; returns its length in milliseconds.</summary>
    long Join(IReadOnlyList<(string? File, int SilenceAfterMs)> parts, string output);

    /// <summary>Writes a WAV file of <paramref name="format"/> (its fmt chunk) and <paramref name="data"/>.</summary>
    void Write(string output, byte[] format, ReadOnlySpan<byte> data);

    /// <summary>The samples and the rate of a mono 16-bit PCM file.</summary>
    (float[] Samples, int SampleRate) ReadMonoPcm16(string path);

    /// <summary>The fmt chunk and the sample bytes of a WAV file.</summary>
    (byte[] Format, byte[] Samples) Read(string path);

    /// <summary>The length of a WAV file in milliseconds, from its header.</summary>
    long DurationMs(string path);

    /// <summary>The length of the WAV in <paramref name="stream"/> in milliseconds, from its header.</summary>
    long DurationMs(Stream stream);
}
