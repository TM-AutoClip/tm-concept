namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="ScoreMoodShape"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IScoreMoodShape
{
    /// <summary>A minor key.</summary>
    bool Minor { get; }

    /// <summary>The chords of four bars, as scale degrees 0–6.</summary>
    IReadOnlyList<int> Progression { get; }

    /// <summary>0 = calm and sparse, 1 = loud and busy.</summary>
    double Energy { get; }

    /// <summary>The tempo when the prompt gives none.</summary>
    int Bpm { get; }
}
