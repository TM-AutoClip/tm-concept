namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicGain" />
/// <remarks>
/// One linear gain, the smallest of three (music 5): the way to <see cref="MusicGenerationRules.LevelLufs"/>, the room under
/// <see cref="MusicGenerationRules.LevelCeilingDbtp"/> (a piece already over the ceiling is turned down, never limited) and
/// <see cref="MusicGenerationRules.LevelMaxLiftDb"/> (a very quiet piece is not lifted further: its noise would come up with it).
/// </remarks>
public sealed class MusicGain : IMusicGain
{
    /// <inheritdoc />
    public double GainDb(IMusicLoudness loudness)
    {
        ArgumentNullException.ThrowIfNull(loudness);
        if (!double.IsFinite(loudness.IntegratedLufs))
        {
            // Silence (or a piece too short to measure): left as it is; lifting it would only lift its noise.
            return 0;
        }

        var gain = Math.Min(MusicGenerationRules.LevelLufs - loudness.IntegratedLufs, MusicGenerationRules.LevelMaxLiftDb);
        return double.IsFinite(loudness.TruePeakDbtp) ? Math.Min(gain, MusicGenerationRules.LevelCeilingDbtp - loudness.TruePeakDbtp) : gain;
    }
}
