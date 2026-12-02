using System.Text.RegularExpressions;
using TMConcept.Core.Render;

namespace TMConcept.Core.Engines;

/// <summary>
/// The static check that a video's code shows its scene images (20 Nov 2026; a small local model copied the repair example, which drew no
/// image, and the video showed only a coloured background although every scene had one). It runs only when the input has images and only
/// asks for the engine's own way of reading <c>scene.image</c> and putting it on screen: HyperFrames an <c>img</c> element, a CSS background
/// (<c>backgroundImage</c>, or <c>url(…)</c> in <c>background</c> / <c>cssText</c>) or an SVG <c>image</c> with an <c>href</c> (the last two
/// since the 0.1.30 review: valid designs were refused), Remotion <c>Img</c> / <c>staticFile</c>, Revideo <c>Img</c>. It is kept loose on purpose: a
/// finding costs a repair, and the frame check after the render (<see cref="Videos.FrameCheck"/>) still sees what is really shown. The
/// engine's way and its hint are the engine's own (<see cref="IEngineDialect.ShowsPicture"/>, <see cref="IEngineDialect.ImageUseHint"/>, S7).
/// </summary>
public sealed partial class ImageUseCheck : IImageUseCheck
{
    /// <summary>The start of the finding (the repair prompt names its fix by it).</summary>
    public const string FindingStart = "Scene images are never shown";

    /// <summary>The finding when <paramref name="input"/> has scene images and <paramref name="code"/> does not show them; null otherwise.</summary>
    public string? Finding(IEngineDialect engine, string? code, RenderInput input)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(input);
        if (!input.Scenes.Any(s => s.Image.Length > 0) || Shows(engine, code ?? string.Empty))
        {
            return null;
        }

        return FindingStart + ": " + engine.ImageUseHint;
    }

    /// <summary>
    /// Whether <paramref name="code"/> reads the scene image and has the engine's way of showing a picture, or hands the scenes to the
    /// engine's tested templates that show every image themselves (<see cref="IEngineDialect.ShowsImagesItself"/>, Three.js strict mode).
    /// </summary>
    public bool Shows(IEngineDialect engine, string code)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(code);
        return engine.ShowsImagesItself(code) || (ReadsImage().IsMatch(code) && engine.ShowsPicture(code));
    }

    /// <summary><c>.image</c> read as a property, or <c>image</c> taken out of a scene by destructuring.</summary>
    [GeneratedRegex(@"\.image\b|[{,]\s*image\s*[,}:]")]
    private static partial Regex ReadsImage();
}
