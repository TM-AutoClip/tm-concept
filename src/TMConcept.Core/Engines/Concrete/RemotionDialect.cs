using System.Text.RegularExpressions;

namespace TMConcept.Core.Engines;

/// <summary>
/// Remotion (S7, B21): a React module that exports <c>Scene</c>, imports only remotion, react, <c>./input</c> and <c>./tm</c>, shows pictures
/// with <c>Img</c> / <c>staticFile</c> and renders with the browser inside its own packages.
/// </summary>
public sealed partial class RemotionDialect : EngineDialectBase
{
    /// <inheritdoc />
    public override EngineKind Kind => EngineKind.Remotion;

    /// <inheritdoc />
    public override IReadOnlyList<string> AllowedImports { get; } = ["remotion", "react", "./input", "./tm"];

    /// <inheritdoc />
    public override Regex RequiredExport => Scene();

    /// <inheritdoc />
    public override string RequiredExportDescription => "export const Scene (or export function Scene)";

    /// <inheritdoc />
    /// <remarks>The engine serves its project's public/ folder (Remotion: <c>staticFile</c>, Revideo: an address starting with "/").</remarks>
    public override string ImageFolder => "public";

    /// <inheritdoc />
    public override string ImageUseHint => "read each scene's scene.image and show it full frame with <Img src={staticFile(scene.image)} />.";

    /// <inheritdoc />
    public override string HelperPrompt => """
        - Helpers: `import {tmColor, tmFont, TmTitle} from './tm';` tmColor(input, name) gives a colour, tmFont(input) the font family,
        <TmTitle input={input} text={…} /> a title already styled and placed (wrap it in an element to animate it).
        """;

    /// <inheritdoc />
    public override bool UsesSharedBrowser => false;

    /// <inheritdoc />
    public override long PackageBytes => 230_000_000;

    /// <inheritdoc />
    public override bool ShowsPicture(string code) => Picture().IsMatch(code);

    [GeneratedRegex(@"\bexport\s+(?:const|function)\s+Scene\b")]
    private static partial Regex Scene();

    [GeneratedRegex(@"<\s*(Img|img)\b|staticFile\s*\(")]
    private static partial Regex Picture();
}
