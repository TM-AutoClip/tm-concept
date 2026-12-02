using TMConcept.Core.Styles;

namespace TMConcept.Core.Render;

/// <summary>
/// Puts a video's settings into its render input (S1, 28 Nov 2026; before, a static class that took the resolver as a parameter): the old
/// three-colour theme and the resolved style tokens the code and the app's helpers read.
/// </summary>
public interface IRenderStyleBuilder
{
    /// <summary>Applies <paramref name="style"/> to <paramref name="input"/> (nothing when it is <c>null</c>: a video made before templates).</summary>
    void Apply(RenderInput input, IVideoSettings? style);

    /// <summary>The tokens of the settings for a video language (the font may fall back for Cyrillic, the closing card depends on the language).</summary>
    RenderStyle Tokens(IVideoSettings style, string language);

    /// <summary>
    /// The faces of a font for the page: regular and bold (a single-weight font claims every weight), italic and bold italic when the font
    /// has them.
    /// </summary>
    List<RenderFontFace> Faces(VideoFont font);
}
