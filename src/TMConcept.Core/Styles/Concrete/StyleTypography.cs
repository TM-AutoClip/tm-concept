namespace TMConcept.Core.Styles;

/// <summary>
/// The choices of a template that depend on its kinds (0.1.88: moved out of the static VideoStyleRules, whose lookups and calculations without
/// a decision stay static, S1 rule of 28 Nov 2026): a font by id (a shipped one or one installed here, <see cref="ISystemFonts"/>), the
/// weights and slant of the font emphasis, and the verb of a closing platform.
/// </summary>
public sealed class StyleTypography(ISystemFonts systemFonts) : IStyleTypography
{
    /// <summary>A font by id (a shipped one, or one installed on this computer); <c>null</c> when unknown or not installed here.</summary>
    public VideoFont? FindFont(string? id) => VideoFonts.All.FirstOrDefault(f => f.Id == id) ?? systemFonts.Find(id);

    /// <summary>The weight of on-screen text (CSS: 400 or 700; <see cref="FontEmphasis.Auto"/> is regular).</summary>
    public int TextWeight(IIdentitySettings style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return style.FontEmphasis is FontEmphasis.Bold or FontEmphasis.BoldItalic ? 700 : 400;
    }

    /// <summary>The weight of titles (<see cref="FontEmphasis.Auto"/> keeps them bold, any other choice is used as it is).</summary>
    public int TitleWeight(IIdentitySettings style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return style.FontEmphasis == FontEmphasis.Auto ? 700 : TextWeight(style);
    }

    /// <summary>The text is italic.</summary>
    public bool Italic(IIdentitySettings style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return style.FontEmphasis is FontEmphasis.Italic or FontEmphasis.BoldItalic;
    }

    /// <summary>
    /// The subtitles are bold: <see cref="FontEmphasis.Auto"/> when the font has a bold weight (the look before), else the chosen weight.
    /// </summary>
    public bool SubtitlesBold(IIdentitySettings style, VideoFont font)
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(font);
        return style.FontEmphasis == FontEmphasis.Auto ? font.BoldFile is not null : TextWeight(style) == 700;
    }

    /// <summary>The verb a platform uses: YouTube subscribe, Instagram and TikTok follow.</summary>
    public ClosingWording Wording(ClosingPlatform platform) =>
        platform == ClosingPlatform.YouTube ? ClosingWording.Subscribe : ClosingWording.Follow;
}
