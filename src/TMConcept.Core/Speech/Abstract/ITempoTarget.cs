namespace TMConcept.Core.Speech;

/// <summary>The read side of <see cref="TempoTarget"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ITempoTarget
{
    /// <summary>See <see cref="TempoTarget.BeatsPer10Seconds"/>.</summary>
    double BeatsPer10Seconds { get; }

    /// <summary>See <see cref="TempoTarget.CameraShare"/>.</summary>
    double CameraShare { get; }

    /// <summary>See <see cref="TempoTarget.Eases"/>.</summary>
    IReadOnlyList<string> Eases { get; }

    /// <summary>See <see cref="TempoTarget.Checked"/>.</summary>
    bool Checked { get; }

    /// <summary>The ease of a camera move whose plan names none or an unknown one.</summary>
    string DefaultEase { get; }
}
