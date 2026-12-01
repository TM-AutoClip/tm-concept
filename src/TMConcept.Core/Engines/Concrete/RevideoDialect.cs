using System.Text.RegularExpressions;

namespace TMConcept.Core.Engines;

/// <summary>
/// Revideo (S7, B21): a module whose default export is <c>makeScene2D</c>, imports only its packages, <c>./input</c> and <c>./tm</c>, shows
/// pictures with <c>Img</c> and draws on a canvas, so its code spreads the outline helper into every text itself.
/// </summary>
public sealed partial class RevideoDialect : EngineDialectBase
{
    /// <inheritdoc />
    public override EngineKind Kind => EngineKind.Revideo;

    /// <inheritdoc />
    public override IReadOnlyList<string> AllowedImports { get; } = ["@revideo/2d", "@revideo/core", "./input", "./tm"];

    /// <inheritdoc />
    public override Regex RequiredExport => Scene();

    /// <inheritdoc />
    public override string RequiredExportDescription => "export default makeScene2D('scene', function* (view) { … })";

    /// <inheritdoc />
    /// <remarks>The engine serves its project's public/ folder (Remotion: <c>staticFile</c>, Revideo: an address starting with "/").</remarks>
    public override string ImageFolder => "public";

    /// <inheritdoc />
    public override string ImageUseHint => "read each scene's scene.image and show it full frame with <Img src={'/' + scene.image} />.";

    /// <inheritdoc />
    public override string HelperPrompt => """
        - Helpers: `import {tmColor, tmFont, tmOutline} from './tm';` tmColor(input, name) gives a colour, tmFont(input) the font family (Txt fontFamily),
        tmOutline(input) the readable-text props of a Txt.
        """;

    /// <inheritdoc />
    public override string ReadableTextLine => "- Readable text: spread tmOutline(input) into every Txt (an outline in the colour opposite to the text).\n";

    /// <inheritdoc />
    public override long PackageBytes => 160_000_000;

    /// <inheritdoc />
    public override bool ShowsPicture(string code) => Picture().IsMatch(code);

    [GeneratedRegex(@"\bexport\s+default\s+makeScene2D\s*\(")]
    private static partial Regex Scene();

    [GeneratedRegex(@"<\s*Img\b|new\s+Img\s*\(")]
    private static partial Regex Picture();
}
