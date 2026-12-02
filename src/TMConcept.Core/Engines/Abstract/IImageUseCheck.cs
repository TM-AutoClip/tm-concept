using System.Text.RegularExpressions;
using TMConcept.Core.Render;

namespace TMConcept.Core.Engines;

/// <summary>The contract of <see cref="ImageUseCheck"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IImageUseCheck
{
    /// <summary>The finding when <paramref name="input"/> has scene images and <paramref name="code"/> does not show them; null otherwise.</summary>
    string? Finding(IEngineDialect engine, string? code, RenderInput input);

    /// <summary>
    /// Whether <paramref name="code"/> reads the scene image and has the engine's way of showing a picture, or hands the scenes to the
    /// engine's tested templates that show every image themselves (<see cref="IEngineDialect.ShowsImagesItself"/>, Three.js strict mode).
    /// </summary>
    bool Shows(IEngineDialect engine, string code);
}
