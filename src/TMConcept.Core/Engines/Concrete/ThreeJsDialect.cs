using System.Text.RegularExpressions;

namespace TMConcept.Core.Engines;

/// <summary>
/// Three.js (1 Dec 2026, the developer's request; MIT, pinned three.js from npm): a plain script that sets <c>window.renderFrame = function (t)
/// {…}</c> (free mode) or is one call of the app's tested templates <c>TM3.video({…})</c> (strict mode, <see cref="EngineCodeMode.Templates"/>;
/// in that mode nothing else is accepted, <see cref="FollowsMode"/>).
/// The global <c>THREE</c> and the app's <c>TM3</c> helpers are loaded before it. It shows a picture as a texture (<c>TM3.imagePlane</c>,
/// <c>TM3.texture</c> or a <c>TextureLoader</c>), the templates show every scene image themselves, and the whole frame is drawn by time, so the
/// time and randomness rules of <see cref="EngineCodeCheck"/> always apply. The page is the HyperFrames page and renders with the shared
/// browser; the template colours and font are CSS variables there, and titles are page elements over the 3D picture.
/// </summary>
public sealed partial class ThreeJsDialect : EngineDialectBase
{
    /// <inheritdoc />
    public override EngineKind Kind => EngineKind.ThreeJs;

    /// <inheritdoc />
    public override Regex RequiredExport => Frame();

    /// <inheritdoc />
    public override string RequiredExportDescription =>
        "window.renderFrame = function (t) { … } (or, in the strict mode, exactly one call TM3.video({ … }))";

    /// <inheritdoc />
    public override string ImageUseHint =>
        "read each scene's scene.image and show it full frame on a plane (layer.add(TM3.imagePlane(scene.image))), visible during its scene.";

    /// <inheritdoc />
    public override string HelperPrompt => """
        - Helpers (TM3, loaded before your file): TM3.color(name) a palette colour as a THREE.Color; TM3.css(name) the same colour as text;
        TM3.title(text) a title element already styled and placed over the 3D picture (set its style.opacity in renderFrame). Prefer them.
        """;

    /// <inheritdoc />
    public override string ColourVariables => " (TM3.color(name) / TM3.css(name) give them)";

    /// <inheritdoc />
    public override string FontVariable => " and is the font of TM3.title";

    /// <inheritdoc />
    /// <remarks>three.js r187 from npm (about 21 MB unpacked); the HyperFrames packages it renders with are a separate engine.</remarks>
    public override long PackageBytes => 25_000_000;

    /// <inheritdoc />
    /// <remarks>The page and the frame capture are HyperFrames' (no second browser, no second capture program).</remarks>
    public override IReadOnlyList<EngineKind> RendersWith { get; } = [EngineKind.HyperFrames];

    /// <inheritdoc />
    public override bool ShowsPicture(string code) => Picture().IsMatch(code);

    /// <inheritdoc />
    /// <remarks>Only a file that is the single template call (<see cref="TemplateCall"/>): a <c>TM3.video</c> next to code of its own may not show them.</remarks>
    public override bool ShowsImagesItself(string code) => TemplateCall(code ?? string.Empty);

    /// <inheritdoc />
    public override bool FollowsMode(string code, EngineCodeMode mode) => mode switch
    {
        EngineCodeMode.Templates => TemplateCall(code ?? string.Empty),
        _ => true,
    };

    /// <inheritdoc />
    public override string ModeDescription(EngineCodeMode mode) => mode switch
    {
        EngineCodeMode.Templates => "exactly one call TM3.video({ … }); whose object holds only settings (texts, numbers, true / false, lists "
            + "and objects of them) and nothing else: no function, variable, assignment, window.renderFrame or other statement",
        _ => RequiredExportDescription,
    };

    /// <inheritdoc />
    /// <remarks>A Three.js frame is always a pure function of the time.</remarks>
    public override bool DrawsByTime(string code) => true;

    /// <summary>
    /// Whether <paramref name="code"/> is exactly one <c>TM3.video({…});</c> whose argument is one object literal of plain values (1 Dec 2026
    /// review): read token by token (strings, numbers, keys, true / false / null, braces, brackets, colons, commas and comments), so a second
    /// statement, a function, an assignment, a call or a template string inside it is refused, and the object closes only at its end.
    /// </summary>
    private static bool TemplateCall(string code)
    {
        var call = Call().Match(code);
        if (!call.Success)
        {
            return false;
        }

        var body = call.Groups[1].Value;
        var tokens = new List<string>();
        var at = 0;
        while (at < body.Length)
        {
            var token = Token().Match(body, at);
            if (!token.Success || token.Length == 0)
            {
                return false;
            }

            at += token.Length;
            if (!token.Groups["skip"].Success)
            {
                tokens.Add(token.Value);
            }
        }

        return PlainObject(tokens);
    }

    /// <summary>The tokens are one object literal: braces and brackets that close only at its end, and every bare word a key or a constant.</summary>
    private static bool PlainObject(List<string> tokens)
    {
        if (tokens.Count < 2 || tokens[0] != "{" || tokens[^1] != "}")
        {
            return false;
        }

        var depth = 0;
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (token is "{" or "[")
            {
                depth++;
            }
            else if (token is "}" or "]")
            {
                depth--;
                if (depth < 0 || (depth == 0 && i != tokens.Count - 1))
                {
                    return false;
                }
            }
            else if (Word().IsMatch(token) && token is not ("true" or "false" or "null") && (i + 1 >= tokens.Count || tokens[i + 1] != ":"))
            {
                return false;
            }
        }

        return depth == 0;
    }

    [GeneratedRegex(@"window\.renderFrame\s*=|\bTM3\s*\.\s*video\s*\(")]
    private static partial Regex Frame();

    /// <summary>The whole file is one <c>TM3.video(…)</c> with a braced argument (its inside is read by <see cref="Token"/>).</summary>
    [GeneratedRegex(@"\A\s*TM3\s*\.\s*video\s*\(\s*(\{[\s\S]*\})\s*\)\s*;?\s*\z")]
    private static partial Regex Call();

    /// <summary>One token of a plain object literal, from exactly where the last one ended (a template string or any operator matches nothing).</summary>
    [GeneratedRegex(@"\G(?:(?<skip>\s+|//[^\n]*|/\*[\s\S]*?\*/)|""(?:[^""\\\n]|\\.)*""|'(?:[^'\\\n]|\\.)*'|[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?|[A-Za-z_$][\w$]*|[{}\[\]:,])")]
    private static partial Regex Token();

    [GeneratedRegex(@"\A[A-Za-z_$][\w$]*\z")]
    private static partial Regex Word();

    [GeneratedRegex(@"\bTM3\s*\.\s*(imagePlane|texture)\s*\(|\bTextureLoader\b|\bmap\s*:")]
    private static partial Regex Picture();
}
