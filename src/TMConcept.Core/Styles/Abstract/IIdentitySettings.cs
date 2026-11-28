namespace TMConcept.Core.Styles;

/// <summary>
/// The template's identity of a video (S1, 28 Nov 2026): what the app draws and how the video ends — subtitles, word highlight, progress bar,
/// readable text, font, titles, palette and closing. A saved template has these (<see cref="TemplateIdentity"/>), and so has a video's frozen
/// settings (<see cref="VideoSettings"/>); a reader never knows which one it got.
/// </summary>
public interface IIdentitySettings
{
    /// <summary>Subtitles burned into the picture.</summary>
    bool Subtitles { get; }

    /// <summary>Word-by-word highlighted subtitles (<see cref="Styles.WordHighlight"/>).</summary>
    bool WordHighlight { get; }

    /// <summary>The app draws a progress bar.</summary>
    bool ProgressBar { get; }

    /// <summary>Outline and shadow in the opposite colour around text.</summary>
    bool ReadableText { get; }

    /// <summary>The font id (<see cref="VideoFonts"/> or an installed font's).</summary>
    string FontId { get; }

    /// <summary>Weight and slant of the text.</summary>
    FontEmphasis FontEmphasis { get; }

    /// <summary>How titles are drawn.</summary>
    TitleStyle TitleStyle { get; }

    /// <summary>Where titles sit.</summary>
    TitlePosition TitlePosition { get; }

    /// <summary>The palette id (<see cref="VideoPalettes"/>, or <see cref="VideoPalettes.CustomId"/>).</summary>
    string PaletteId { get; }

    /// <summary>The own colours when <see cref="PaletteId"/> is <see cref="VideoPalettes.CustomId"/>.</summary>
    VideoPalette? CustomPalette { get; }

    /// <summary>The name of the saved palette the own colours came from (empty when they were made in the template).</summary>
    string CustomPaletteName { get; }

    /// <summary>Where the closing call to action goes.</summary>
    ClosingPlacement Closing { get; }

    /// <summary>The closing sentence.</summary>
    ClosingPhrase ClosingPhrase { get; }

    /// <summary>The platform whose wording the closing uses.</summary>
    ClosingPlatform ClosingPlatform { get; }
}
