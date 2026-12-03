namespace TMConcept.Core.Music;

/// <summary>
/// The one level step of every made piece (music 5, 3 Dec 2026; the developer heard hiss and crackle in made pieces): its integrated loudness
/// and true peak measured, one linear gain (<see cref="IMusicGain"/>: to <see cref="MusicGenerationRules.LevelLufs"/>, never over
/// <see cref="MusicGenerationRules.LevelCeilingDbtp"/>, lifted at most <see cref="MusicGenerationRules.LevelMaxLiftDb"/>), resampled once to
/// <see cref="MusicGenerationRules.LevelSampleRate"/>, written as 24-bit FLAC. No limiter, no compressor, no clipping: the music's own shape and
/// its noise stay as the model made them. The music page and the video's music both pass here (<see cref="IMusicProducer"/>). A failure throws
/// <see cref="MusicGenerationException"/>.
/// </summary>
public interface IMusicLevel
{
    /// <summary>Levels <paramref name="music"/> into <see cref="MusicGenerationRules.LevelledName"/> in <paramref name="folder"/>; the same piece and price at its new file.</summary>
    Task<GeneratedMusic> LevelAsync(GeneratedMusic music, string folder, CancellationToken cancellationToken);
}
