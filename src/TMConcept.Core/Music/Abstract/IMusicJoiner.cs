namespace TMConcept.Core.Music;

/// <summary>
/// Joins the pieces of one piece of music (music 1, with the app's ffmpeg): each to the next with a cross-fade, cut to exactly the asked length
/// with a short fade at its end, written as a 32-bit float WAV (review of music 5: what goes over full scale is kept for the level step, which
/// writes the FLAC). A failure throws <see cref="MusicGenerationException"/>.
/// </summary>
public interface IMusicJoiner
{
    /// <summary>Joins <paramref name="files"/> into <paramref name="output"/> of <paramref name="seconds"/> with <paramref name="crossfadeSeconds"/> between two.</summary>
    Task JoinAsync(IReadOnlyList<string> files, double crossfadeSeconds, int seconds, string output, CancellationToken cancellationToken);
}
