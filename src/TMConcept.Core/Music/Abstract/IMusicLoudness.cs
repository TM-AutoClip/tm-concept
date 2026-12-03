namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicLoudness"/> (code layout: every record is bound to a contract of its own).</summary>
public interface IMusicLoudness
{
    /// <summary>The integrated loudness (LUFS; negative infinity for silence under the absolute gate).</summary>
    double IntegratedLufs { get; }

    /// <summary>The true peak (dBTP, 4× oversampled; negative infinity for digital silence).</summary>
    double TruePeakDbtp { get; }
}
