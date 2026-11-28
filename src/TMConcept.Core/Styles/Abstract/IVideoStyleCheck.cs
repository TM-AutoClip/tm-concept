namespace TMConcept.Core.Styles;

/// <summary>The template check of a video code (S1, 28 Nov 2026: a DI service; the rules are in <see cref="VideoStyleCheck"/>).</summary>
public interface IVideoStyleCheck
{
    /// <summary>
    /// Checks <paramref name="code"/> against <paramref name="style"/> for a video in <paramref name="language"/> (the font may fall back for
    /// Cyrillic, <see cref="IStyleResolver.Font"/>).
    /// </summary>
    VideoStyleCheckResult Check(string code, IIdentitySettings style, string language);
}
