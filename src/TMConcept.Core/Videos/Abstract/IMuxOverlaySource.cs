using TMConcept.Core.Media;
using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Videos;

/// <summary>
/// What the mux draws over the video (0.1.88, big classes 3: a part of the video assembly, was in <see cref="VideoAssembler"/>).
/// </summary>
public interface IMuxOverlaySource
{
    /// <summary>The overlay of <paramref name="save"/> with its <paramref name="cues"/>: subtitles, progress bar, closing card and channel photo.</summary>
    Task<MuxOverlay> OverlayAsync(VersionSave save, IReadOnlyList<SubtitleCue> cues, CancellationToken cancellationToken);
}
