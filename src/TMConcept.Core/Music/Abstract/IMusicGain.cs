namespace TMConcept.Core.Music;

/// <summary>The gain of a made piece from its measured loudness (music 5; pure, tests read it).</summary>
public interface IMusicGain
{
    /// <summary>
    /// The gain in dB that takes <paramref name="loudness"/> to the target loudness, lowered so the true peak stays under the ceiling and at
    /// most the largest lift; 0 for a piece that was not measured or is silent (under the measure's absolute gate).
    /// </summary>
    double GainDb(IMusicLoudness loudness);
}
