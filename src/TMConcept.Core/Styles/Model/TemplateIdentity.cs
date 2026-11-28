namespace TMConcept.Core.Styles;

/// <summary>
/// A template's identity (S1, 28 Nov 2026, B1 of the code layout report; the part of <see cref="VideoStyle"/> the channel is recognised by):
/// what the app draws and how the video ends — subtitles, word highlight, progress bar, readable text, font, titles, palette and closing.
/// Saved in the template's JSON and copied into a video's frozen settings (<see cref="VideoSettings"/>); readers take
/// <see cref="IIdentitySettings"/>.
/// </summary>
public sealed class TemplateIdentity : IIdentitySettings
{
    /// <summary>Subtitles burned into the picture (when off, the code never sees the narration and may not draw it).</summary>
    public bool Subtitles { get; set; } = true;

    /// <summary>
    /// Word-by-word highlighted subtitles (0.1.34, <see cref="Styles.WordHighlight"/>): the word being said in the accent colour, in the way of
    /// the video's drawing style (the profile's look, <see cref="ILookSettings"/>). Off by default; only with <see cref="Subtitles"/>.
    /// </summary>
    public bool WordHighlight { get; set; }

    /// <summary>Progress bar drawn by the app (off by default; when off, the code may not draw a progress bar, timer or scene counter).</summary>
    public bool ProgressBar { get; set; }

    /// <summary>
    /// Readable text (0.1.24, on by default; a template saved before has it on too): subtitles and on-screen text get an outline and a soft
    /// shadow in the colour opposite to the text colour (<see cref="PaletteColors.Opposite"/>), so text stays readable over an image or a
    /// scene of its own colour.
    /// </summary>
    public bool ReadableText { get; set; } = true;

    /// <summary>
    /// Font id from <see cref="VideoFonts"/>, or an installed font's (<see cref="SystemFonts"/>, "system:Times New Roman") for titles,
    /// on-screen text and subtitles.
    /// </summary>
    public string FontId { get; set; } = VideoFonts.DefaultId;

    /// <summary>Weight and slant of the text (0.1.24; <see cref="FontEmphasis.Auto"/> = the look before).</summary>
    public FontEmphasis FontEmphasis { get; set; } = FontEmphasis.Auto;

    /// <summary>How titles are drawn.</summary>
    public TitleStyle TitleStyle { get; set; } = TitleStyle.Plain;

    /// <summary>Where titles sit (3×3 grid).</summary>
    public TitlePosition TitlePosition { get; set; } = TitlePosition.TopCenter;

    /// <summary>Colour palette id from <see cref="VideoPalettes"/>, or <see cref="VideoPalettes.CustomId"/> for the template's own colours.</summary>
    public string PaletteId { get; set; } = VideoPalettes.DefaultId;

    /// <summary>
    /// The template's own colours when <see cref="PaletteId"/> is <see cref="VideoPalettes.CustomId"/> (0.1.24); <c>null</c> otherwise. A
    /// copy, also when they came from a saved palette.
    /// </summary>
    public VideoPalette? CustomPalette { get; set; }

    /// <summary>The name of the saved palette the own colours came from (shown in the editor; empty when they were made here).</summary>
    public string CustomPaletteName { get; set; } = string.Empty;

    /// <summary>Where the closing call to action goes.</summary>
    public ClosingPlacement Closing { get; set; } = ClosingPlacement.Off;

    /// <summary>The closing sentence.</summary>
    public ClosingPhrase ClosingPhrase { get; set; } = ClosingPhrase.WhatsNext;

    /// <summary>The platform whose wording the closing uses (subscribe or follow).</summary>
    public ClosingPlatform ClosingPlatform { get; set; } = ClosingPlatform.YouTube;
}
