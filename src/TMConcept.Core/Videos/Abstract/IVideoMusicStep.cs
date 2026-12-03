using Microsoft.Extensions.Logging;
using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Core.Render;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Videos;

/// <summary>Prepares and settles a video's music (code layout: callers depend on this contract).</summary>
public interface IVideoMusicStep
{
    /// <summary>
    /// The template's background music for a run, checked before anything is paid for: off = <c>null</c>. A new version uses the copy kept in
    /// <paramref name="keptVersion"/>'s <see cref="VideoFolders.Music"/> folder with its asset record line, so it sounds the same even when the
    /// original was moved or the library removed.
    /// </summary>
    Task<PreparedMusic?> PrepareAsync(IMusicSettings? style, string? keptVersion, string work, CancellationToken cancellationToken);

    /// <summary>
    /// Lays the music under the timed <paramref name="input"/> (and, with <paramref name="align"/>, moves its scene changes onto the beats; the
    /// scene plans' beats are timed again). Returns the music to mix; <paramref name="music"/> null = null.
    /// </summary>
    /// <param name="spend">Gets what generated music cost (its USD and whether that is exact) as soon as it is made (0.1.46).</param>
    /// <param name="progress">Gets how far the music model is while it makes the piece (0.1.61; the video's step row shows it).</param>
    /// <param name="videoHint">
    /// The music the image prompt call chose for a video the app does not plan (0.1.72, <see cref="VideoRun.MusicHint"/>): it chooses the mood,
    /// style and tempo when no scene has a plan hint (before, such a video always got the calm cinematic defaults). The music still covers the
    /// whole video (the window comes from the scene plans only).
    /// </param>
    /// <param name="videoId">The video a generated piece is made for (music 3: its link in "Müziklerim", where every piece a video makes is kept); null = none.</param>
    Task<PreparedMusic?> SettleAsync(PreparedMusic? music, IVideoSettings? style, RenderInput input, IReadOnlyList<SpeechClip?> clips, string work, bool align, CancellationToken cancellationToken, Action<decimal, bool>? spend = null, IProgress<MusicProgress>? progress = null, MusicHint? videoHint = null, Guid? videoId = null);
}
