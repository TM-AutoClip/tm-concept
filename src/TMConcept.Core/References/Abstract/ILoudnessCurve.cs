namespace TMConcept.Core.References;

/// <summary>The contract of <see cref="LoudnessCurve"/>: the loudness of a reference's sound over time.</summary>
public interface ILoudnessCurve
{
    /// <summary>The RMS loudness (dB) of <paramref name="samples"/> every <paramref name="stepSeconds"/>.</summary>
    double[] Rms(ReadOnlySpan<float> samples, int sampleRate, double stepSeconds);
}
