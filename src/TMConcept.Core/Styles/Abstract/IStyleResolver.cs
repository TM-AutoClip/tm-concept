namespace TMConcept.Core.Styles;

/// <summary>
/// The decisions a video's settings resolve to (S1, 28 Nov 2026, B3 of the code layout report; before, static methods of
/// <see cref="VideoStyleRules"/> called from 29 files): which palette, font and closing a video uses, the silent hold of the closing card,
/// the narration's silences and whether subtitles, the progress bar and music are on. One service from DI, so a reader can be tested with
/// another and a new rule has one place. A video without settings (made before templates) keeps its old behaviour.
/// </summary>
public interface IStyleResolver
{
    /// <summary>The palette; the default one when there are no settings or the id is unknown (a removed palette).</summary>
    VideoPalette Palette(IIdentitySettings? style);

    /// <summary>
    /// The font for a video language: the default when there are no settings or the id is unknown, and
    /// <see cref="VideoFonts.CyrillicFallbackId"/> when the language is written in Cyrillic and the font cannot draw it.
    /// </summary>
    VideoFont Font(IIdentitySettings? style, string language);

    /// <summary>
    /// The font a cover's hook is written in for a video language (plan 0.1.93): <see cref="VideoFonts.CoverId"/>, and
    /// <see cref="VideoFonts.CyrillicFallbackId"/> when the language is written in Cyrillic (the same rule as <see cref="Font"/>).
    /// </summary>
    VideoFont CoverFont(string language);

    /// <summary>
    /// The settings name an installed font that is not on this computer (moved to another computer, or uninstalled): the video uses the
    /// default font and the caller logs a warning.
    /// </summary>
    bool FontMissing(IIdentitySettings? style);

    /// <summary>
    /// The closing of a video in its language. <c>null</c> when there are no settings, the closing is off, or the language has no sentences
    /// (<see cref="ClosingMissing"/> tells the last case apart so the caller can log a warning; the video is still made).
    /// </summary>
    ClosingText? Closing(IIdentitySettings? style, string language);

    /// <summary>The settings ask for a closing but the language has no sentences (the closing is skipped with a warning).</summary>
    bool ClosingMissing(IIdentitySettings? style, string language);

    /// <summary>
    /// The silent hold added to the end of the last scene for the closing card (<see cref="StyleLayout.EndCardSeconds"/> when the card is
    /// shown, else 0): the timing of a new video and of a new version adds it, so the code, the mux and the card agree and the card covers
    /// no narration or content.
    /// </summary>
    long EndHoldMs(IIdentitySettings? style, string language);

    /// <summary>The silences the narration gets (0.1.31): the settings' tempo, the default tempo for a video without settings.</summary>
    Speech.NarrationPacing Pacing(ITempoSettings? style);

    /// <summary>Subtitles are on for this video: its settings decide; a video without them keeps its old field.</summary>
    bool SubtitlesOn(Videos.VideoOptions options);

    /// <summary>The app draws a progress bar on this video (never for a video without settings).</summary>
    bool ProgressBarOn(Videos.VideoOptions options);
}
