using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Styles;

/// <summary>What the app itself draws over a video (subtitles, progress bar, closing card) as one ASS file (S1, 28 Nov 2026: a DI service).</summary>
public interface IStyleOverlay
{
    /// <summary>
    /// The overlay of a video: <paramref name="cues"/> are its subtitles (drawn only when the template has them on), <paramref name="closing"/>
    /// its closing in its language (<see cref="IStyleResolver.Closing"/>; the card only when <see cref="ClosingText.Screen"/>),
    /// <paramref name="channel"/> the channel's name on the card, <paramref name="photo"/> whether the channel photo is laid over it.
    /// <paramref name="needs"/> (0.1.25, readable text only): what each subtitle needs over the video behind it (<see cref="TextBackdrop"/>),
    /// by cue; a stronger edge or a subtle backdrop where the contrast is low. Missing = the normal readable edge.
    /// </summary>
    StyleOverlayResult Build(int width, int height, double durationSeconds, IReadOnlyList<SubtitleCue> cues,
        IVideoSettings style, string language, ClosingText? closing, string channel, bool photo, IReadOnlyList<TextBackdropNeed>? needs = null);
}
