namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="DrumHit"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IDrumHit
{
    /// <summary>The General MIDI drum sound (<see cref="ScoreDrumNotes"/>).</summary>
    int Note { get; }

    /// <summary>The eighth notes of the bar it falls on (0–7).</summary>
    IReadOnlyList<int> Eighths { get; }

    /// <summary>How much softer it plays than the bar's velocity.</summary>
    int Softer { get; }

    /// <summary>The mood's energy from which it plays (0 = always).</summary>
    double MinEnergy { get; }
}
