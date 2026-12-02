using System.Text.RegularExpressions;

namespace TMConcept.Core.Engines;

/// <summary>
/// Static check of the code a model wrote. The code is untrusted input: it is checked before it is written to disk and before it is
/// rendered; any finding means the code is not written and not run (a rejected code is kept as a text file for the user to read).
/// Rule: the code only draws. Its data comes from the render input; no network, files, processes, storage, dynamic code, other windows.
/// <list type="bullet">
/// <item>Imports are allow-listed: the engine's packages and the skeleton's <c>./input</c> file. HyperFrames code has no imports at all.</item>
/// <item>Forbidden patterns: fetch / XMLHttpRequest / WebSocket / EventSource / sendBeacon, dynamic import, eval / Function, require /
/// process / quoted node: modules, storage and cookies, window.open / the page's location and frames, workers and messaging, script / iframe /
/// link tags, http(s) / ws addresses, escapes of ASCII characters and other ways to hide text (fromCharCode, atob), global access by
/// brackets, constructor / __proto__ chains, HTML injection. Ordinary names (a parameter "node: Rect", a variable "location" or "parent")
/// and escapes of non-ASCII characters pass: a false rejection costs a paid repair.</item>
/// <item>A code that draws each frame from the time (Three.js, a HyperFrames file with a 3D layer; <see cref="IEngineDialect.DrawsByTime"/>,
/// 1 Dec 2026) also may not read a clock, use unseeded randomness or timers, make its own renderer or loader, or name a "//host" or a path
/// with "..".</item>
/// </list>
/// This is not the only defense: the HyperFrames page has a content security policy without network, the Remotion bundler resolves only
/// inside the work folder and the engine packages, Revideo's browser gets a dead proxy, and engine processes start without secrets in their
/// environment. What differs between engines (imports, the required structure) is the engine's own <see cref="IEngineDialect"/> (S7).
/// <para>0.1.88: was a static class (it decides what code may run); now a service of the app's container.</para>
/// </summary>
public sealed partial class EngineCodeCheck : IEngineCodeCheck
{
    /// <summary>Longest accepted code.</summary>
    public const int MaxCharacters = 150_000;

    /// <summary>The SVG namespace (allowed: needed by createElementNS).</summary>
    public const string SvgNamespace = "http://www.w3.org/2000/svg";

    /// <summary>The XLink namespace (allowed).</summary>
    public const string XlinkNamespace = "http://www.w3.org/1999/xlink";

    private static readonly (Regex Pattern, string Reason)[] Forbidden =
    [
        (new(@"\bfetch\b", RegexOptions.IgnoreCase), "network request (fetch)"),
        (new(@"XMLHttpRequest|WebSocket|EventSource|sendBeacon|RTCPeerConnection", RegexOptions.IgnoreCase), "network connection"),
        (new(@"\bimport\s*\(|\bimport\s*\.\s*meta\b"), "dynamic import (import() / import.meta)"),
        (new(@"\beval\s*\(|\bnew\s+Function\b|\bFunction\s*\(|setTimeout\s*\(\s*['""`]|setInterval\s*\(\s*['""`]"), "dynamic code"),
        // "node:" only as a quoted module name: a TypeScript annotation such as (node: Rect) is ordinary drawing code.
        (new(@"\brequire\s*\(|\bprocess\s*\.|child_process|['""`]node:|__dirname|__filename"), "Node.js access"),
        (new(@"document\s*\.\s*cookie|localStorage|sessionStorage|indexedDB|caches\s*\.|navigator\s*\.", RegexOptions.IgnoreCase), "browser storage or device access"),
        // The page's own location and frames; a variable called location / top / parent (a map pin, a layout box) is not one of them.
        (new(@"window\s*\.\s*open|\b(window|document|self|globalThis|top|parent|frames)\s*\.\s*location\b|\blocation\s*\.\s*(href|assign|replace|reload)\b|(?<!\b(?:const|let|var)\s+)(?<![\.\w$])location\s*=(?!=)|document\s*\.\s*domain|\bopener\b|\b(window|self|globalThis)\s*\.\s*(top|parent|frames)\b|\b(top|parent)\s*\.\s*(document|postMessage|frames|window)\b"), "another page or window"),
        (new(@"\bWorker\s*\(|SharedWorker|importScripts|postMessage|BroadcastChannel|serviceWorker"), "workers or messaging"),
        (new(@"<\s*(script|iframe|object|embed|link|base|meta|form)\b", RegexOptions.IgnoreCase), "embedded tag (script / iframe / link …)"),
        (new(@"@import|url\s*\(\s*['""]?\s*(https?:|//|data:text)", RegexOptions.IgnoreCase), "external resource (CSS)"),
        (new(@"\b(https?|wss?|ftp|file):", RegexOptions.IgnoreCase), "address (http / ws / file)"),
        // Escapes are checked separately (AsciiEscape): only an escape for an ASCII character can hide a name such as "fetch".
        (new(@"fromCharCode|fromCodePoint|\batob\s*\(|\bbtoa\s*\(|unescape\s*\(|decodeURI"), "hidden text (escape sequences)"),
        (new(@"\b(window|globalThis|self|document)\s*\["), "global access by brackets"),
        (new(@"constructor\s*[\.\[]|\[\s*['""`]constructor|__proto__|prototype\s*\[|Reflect\s*\.|\bProxy\s*\(|defineProperty"), "object chain escape"),
        // Comments are not skipped, on purpose: telling a comment from code needs a real parser ("//" also occurs inside strings and
        // regex literals), and a wrong guess would let code through. A harmless "// no innerHTML" is refused; the prompt says so instead.
        (new(@"innerHTML|outerHTML|insertAdjacentHTML|document\s*\.\s*write|createContextualFragment|DOMParser|srcdoc", RegexOptions.IgnoreCase), "HTML injection (use textContent)"),
    ];

    /// <summary>
    /// The extra rules of a code that draws each frame from the time alone (<see cref="IEngineDialect.DrawsByTime"/>; 1 Dec 2026, Three.js):
    /// frames are drawn out of order and by several browsers, so anything that reads a clock or an unseeded random number gives a different
    /// picture per worker; the one renderer is the app's (its canvas is the one captured), textures are only the scene images in the work
    /// folder, and a protocol-relative "//host" string is an address too.
    /// </summary>
    private static readonly (Regex Pattern, string Reason)[] TimeForbidden =
    [
        // 1 Dec 2026 review: three r187's own Math.random callers too (Vector2/3/4.random(), Vector3.randomDirection(), Quaternion.random(),
        // MathUtils.generateUUID); a method random() WITH an argument (TM3.random(seed)) is the seeded one and passes.
        (new(@"\bMath\s*\.\s*random\b|\brand(Float|Int|FloatSpread)\s*\(|getRandomValues|\bcrypto\s*\.|\.\s*random(Direction)?\s*\(\s*\)|\bgenerateUUID\b"),
            "unseeded randomness (use TM3.random(seed))"),
        // THREE.Timer reads performance.now() in its constructor and update(); Date() without new reads the clock as well.
        (new(@"\bDate\s*\.\s*now\b|\bnew\s+Date\b|\bDate\s*\(|\bperformance\s*\.\s*now\b|\bClock\s*\(|\bTimer\b|\.getDelta\s*\(|\.getElapsed(Time)?\s*\("),
            "clock (draw from t alone)"),
        (new(@"requestAnimationFrame|setAnimationLoop|\bset(Timeout|Interval)\s*\("), "timer or animation loop (the page calls renderFrame(t))"),
        (new(@"\b(WebGLRenderer|WebGPURenderer|WebGL1Renderer)\b|getContext\s*\(\s*['""`](webgl|webgl2|webgpu|experimental-webgl)"), "a renderer of its own (use TM3.renderer())"),
        (new(@"\b(FileLoader|ObjectLoader|BufferGeometryLoader|MaterialLoader|AnimationLoader|ImageBitmapLoader|AudioLoader|CubeTextureLoader|DataTextureLoader|CompressedTextureLoader)\b"), "a loader other than the scene images (use TM3.texture(scene.image))"),
        (new(@"['""`]\s*//[^\s'""`/]"), "address (//host)"),
        (new(@"['""`][^'""`\n]*\.\.[/\\]"), "a path outside the work folder"),
    ];

    /// <summary>The findings of free code (<see cref="Check(IEngineDialect, string?, EngineCodeMode)"/> with <see cref="EngineCodeMode.Free"/>).</summary>
    public IReadOnlyList<string> Check(IEngineDialect engine, string? code) => Check(engine, code, EngineCodeMode.Free);

    /// <summary>
    /// Findings (empty = passed). Each finding: line number, reason and the start of the line. The imports are allow-listed by
    /// <paramref name="engine"/>'s <see cref="IEngineDialect.AllowedImports"/> (0.1.19: also the app's template helpers <c>./tm</c>, an app
    /// file the model cannot change), the required structure is its <see cref="IEngineDialect.RequiredExport"/>, and a file of the strict
    /// <paramref name="mode"/> must be only the template call (<see cref="IEngineDialect.FollowsMode"/>, 1 Dec 2026 review).
    /// </summary>
    public IReadOnlyList<string> Check(IEngineDialect engine, string? code, EngineCodeMode mode)
    {
        ArgumentNullException.ThrowIfNull(engine);
        if (string.IsNullOrWhiteSpace(code))
        {
            return ["The code is empty."];
        }

        if (code.Length > MaxCharacters)
        {
            return [$"The code is too long ({code.Length} characters; at most {MaxCharacters})."];
        }

        if (code.Contains('\0', StringComparison.Ordinal))
        {
            return ["The code contains a NUL character."];
        }

        var findings = new List<string>();
        var lines = code.Split('\n');
        (Regex Pattern, string Reason)[] rules = engine.DrawsByTime(code) ? [.. Forbidden, .. TimeForbidden] : Forbidden;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Replace(SvgNamespace, string.Empty, StringComparison.Ordinal).Replace(XlinkNamespace, string.Empty, StringComparison.Ordinal);
            foreach (var (pattern, reason) in rules)
            {
                if (pattern.IsMatch(line))
                {
                    findings.Add($"line {i + 1}: {reason} — {Head(lines[i])}");
                }
            }

            if (HidesAscii(line))
            {
                findings.Add($"line {i + 1}: hidden text (an escape sequence for an ASCII character) — {Head(lines[i])}");
            }
        }

        var allowed = engine.AllowedImports;
        foreach (Match match in Import().Matches(code))
        {
            var module = match.Groups[2].Value;
            var ok = allowed.Any(p => module == p || (p.EndsWith('/') && module.StartsWith(p, StringComparison.Ordinal)));
            if (!ok)
            {
                findings.Add(allowed.Count == 0
                    ? $"Import not allowed ('{module}'): this engine's code is a plain script."
                    : $"Import not allowed: '{module}' (allowed: {string.Join(", ", allowed)}).");
            }
        }

        if (allowed.Count == 0 && ModuleSyntax().IsMatch(code) && !findings.Any(f => f.StartsWith("Import not allowed (", StringComparison.Ordinal)))
        {
            findings.Add("Module syntax (import / export) is not allowed: this engine's code is a plain script.");
        }

        if (!engine.RequiredExport.IsMatch(code))
        {
            findings.Add($"Required structure missing: {engine.RequiredExportDescription}.");
        }

        if (!engine.FollowsMode(code, mode))
        {
            findings.Add($"Strict mode not followed: the file must be {engine.ModeDescription(mode)}.");
        }

        return findings;
    }

    /// <summary>The code from a model answer: the first code fence (```tsx / ```js …) when there is one, otherwise the whole text.</summary>
    public string ExtractCode(string? answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return string.Empty;
        }

        var match = CodeFence().Match(answer);
        return (match.Success ? match.Groups[1].Value : answer).Replace("\r\n", "\n", StringComparison.Ordinal).Trim() + "\n";
    }

    /// <summary>
    /// Whether a line has a \x, \u or \u{…} escape of an ASCII character (below 0x80): that is how a forbidden name can be spelled without its
    /// letters. Escapes of other characters ("\u2014" for —, "\u00b7" for ·) are ordinary text and pass.
    /// </summary>
    private static bool HidesAscii(string line)
    {
        foreach (Match match in AsciiEscape().Matches(line))
        {
            var hex = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Success ? match.Groups[2].Value : match.Groups[3].Value;
            if (hex.Length > 6 || int.Parse(hex, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture) < 0x80)
            {
                return true;
            }
        }

        return false;
    }

    private static string Head(string line)
    {
        var text = line.Trim();
        return text.Length <= 80 ? text : text[..80] + "…";
    }

    /// <summary>
    /// Module specifier of <c>from '…'</c> and a bare <c>import '…'</c> anywhere on a line, with comments or spaces in between and quoted
    /// names, so a bundler cannot be made to embed a file outside the work folder. Text inside strings or comments is caught too (on purpose).
    /// </summary>
    [GeneratedRegex(@"\b(?:from|import)\b(?:\s|/\*[\s\S]*?\*/|//[^\n]*(?:\n|$))*(['""`])(.*?)\1")]
    private static partial Regex Import();

    [GeneratedRegex(@"\\x([0-9a-fA-F]{2})|\\u\{([0-9a-fA-F]+)\}|\\u([0-9a-fA-F]{4})")]
    private static partial Regex AsciiEscape();


    [GeneratedRegex(@"^\s*(?:import|export)\b", RegexOptions.Multiline)]
    private static partial Regex ModuleSyntax();

    [GeneratedRegex(@"```[a-zA-Z0-9_+-]*[ \t]*\r?\n(.*?)\r?\n?```", RegexOptions.Singleline)]
    private static partial Regex CodeFence();
}
