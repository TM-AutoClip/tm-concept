using System.Text.RegularExpressions;

namespace TMConcept.Core.Engines;

/// <summary>
/// HyperFrames (S7, B21): a plain script that sets <c>window.__timelines["concept"]</c>, shows pictures with an <c>img</c>, a CSS background
/// or an SVG <c>image</c>, has the template colours and font as CSS variables and the <c>window.TM</c> helpers, and is the page the app's scene
/// drawer runs on. Since 1 Dec 2026 it may add a 3D layer with the local three.js when that is installed (<see cref="DrawsByTime"/>).
/// </summary>
public sealed partial class HyperFramesDialect : EngineDialectBase
{
    /// <inheritdoc />
    public override EngineKind Kind => EngineKind.HyperFrames;

    /// <inheritdoc />
    public override Regex RequiredExport => Timeline();

    /// <inheritdoc />
    public override string RequiredExportDescription => "window.__timelines[\"concept\"] = <GSAP timeline>";

    /// <inheritdoc />
    public override string ImageUseHint => "read each scene's scene.image and show it full frame in an img element (picture.src = scene.image).";

    /// <inheritdoc />
    public override string HelperPrompt => """
        - Helpers (window.TM, loaded before your file): TM.color(name) gives a colour; TM.font the font family; TM.stage() the root element;
        TM.title(text) a title element already styled and placed (append it to a scene element, then animate it); TM.figure(pose) an SVG
        stick figure (pose: stand, walk, point, cheer, think; set its style left/top/height as fractions). Prefer them to hand-written layout.
        """;

    /// <inheritdoc />
    public override string ColourVariables => " or CSS var(--tm-<name>)";

    /// <inheritdoc />
    public override string FontVariable => " and is the page's font (var(--tm-font))";

    /// <inheritdoc />
    public override bool SupportsAppDrawer => true;

    /// <inheritdoc />
    public override long PackageBytes => 90_000_000;

    /// <inheritdoc />
    public override bool ShowsPicture(string code) => Picture().IsMatch(code);

    /// <inheritdoc />
    /// <remarks>1 Dec 2026: a HyperFrames file may add a 3D layer with the local three.js (<c>THREE</c>, the app's <c>TM3</c>); that layer is
    /// drawn by time like a Three.js video, so the same rules apply to the whole file.</remarks>
    public override bool DrawsByTime(string code) => Three().IsMatch(code ?? string.Empty);

    // The global THREE or the app's TM3 helpers (1 Dec 2026).
    [GeneratedRegex(@"\b(THREE|TM3)\s*\.")]
    private static partial Regex Three();

    [GeneratedRegex(@"window\.__timelines\s*\[\s*[""']concept[""']\s*\]\s*=")]
    private static partial Regex Timeline();

    [GeneratedRegex(@"createElement\s*\(\s*[""'`]img[""'`]|\.src\s*=|setAttribute(NS)?\s*\([^)]*?[""'`](xlink:)?(src|href)[""'`]|\.href\b|backgroundImage|background-image|\burl\s*\(|\bsrc\s*:", RegexOptions.IgnoreCase)]
    private static partial Regex Picture();
}
