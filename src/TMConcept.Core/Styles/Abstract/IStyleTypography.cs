namespace TMConcept.Core.Styles;

/// <summary>The contract of <see cref="StyleTypography"/>: the font and emphasis choices of a template and the verb of a closing platform.</summary>
public interface IStyleTypography
{
    /// <summary>A font by id (a shipped one, or one installed on this computer); <c>null</c> when unknown or not installed here.</summary>
    VideoFont? FindFont(string? id);

    /// <summary>The weight of on-screen text (CSS: 400 or 700).</summary>
    int TextWeight(IIdentitySettings style);

    /// <summary>The weight of titles.</summary>
    int TitleWeight(IIdentitySettings style);

    /// <summary>The text is italic.</summary>
    bool Italic(IIdentitySettings style);

    /// <summary>The subtitles are bold.</summary>
    bool SubtitlesBold(IIdentitySettings style, VideoFont font);

    /// <summary>The verb a platform uses: YouTube subscribe, Instagram and TikTok follow.</summary>
    ClosingWording Wording(ClosingPlatform platform);
}
