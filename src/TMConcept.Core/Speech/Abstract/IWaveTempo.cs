namespace TMConcept.Core.Speech;

/// <summary>The contract of <see cref="WaveTempo"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IWaveTempo
{
    /// <summary>
    /// Speaks <paramref name="wav"/> (a mono 16-bit PCM file) at <paramref name="speed"/> times its speed, in place; returns its new length in
    /// milliseconds. <see cref="InvalidDataException"/> when the file is not mono 16-bit PCM.
    /// </summary>
    long Apply(string wav, double speed);

    /// <summary>The samples at <paramref name="speed"/> times their speed (about <c>length / speed</c> samples), at the same pitch.</summary>
    float[] Stretch(ReadOnlySpan<float> input, int sampleRate, double speed);
}
