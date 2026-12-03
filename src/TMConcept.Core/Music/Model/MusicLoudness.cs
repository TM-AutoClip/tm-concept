namespace TMConcept.Core.Music;

/// <summary>A made piece's measured loudness (music 5, <see cref="IMusicLevel"/>).</summary>
/// <param name="IntegratedLufs">The integrated loudness (LUFS; negative infinity for silence under the absolute gate).</param>
/// <param name="TruePeakDbtp">The true peak (dBTP; negative infinity for digital silence).</param>
public sealed record MusicLoudness(double IntegratedLufs, double TruePeakDbtp) : IMusicLoudness;
