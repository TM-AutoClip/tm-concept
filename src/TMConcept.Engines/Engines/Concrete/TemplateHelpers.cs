namespace TMConcept.Engines.Engines;

/// <summary>
/// The app's template helper files written into an engine project next to the model's code (the model cannot change them; the video code
/// prompt names what they offer, <see cref="Core.Engines.IEngineDialect.HelperPrompt"/>). They read everything from the input's <c>style</c>
/// (falling back to <c>theme</c> for a video without a template), so the same file serves every video. Ready helpers shorten the code a model
/// writes (fewer output tokens, which matters most for local models) and keep titles, colours and fonts the template's. Since S7 of the code
/// layout report (B21) they are real script files embedded in the assembly (<c>Engines/Files</c>), no longer JavaScript inside C# strings;
/// the text written is the same.
/// </summary>
public static class TemplateHelpers
{
    private static readonly Lazy<string> Script = new(() => Resource("TMConcept.Engines.Helpers.tm.js"));

    private static readonly Lazy<string> Remotion = new(() => Resource("TMConcept.Engines.Helpers.tm.tsx"));

    private static readonly Lazy<string> Revideo = new(() => Resource("TMConcept.Engines.Helpers.tm.ts"));

    private static readonly Lazy<string> Three = new(() => Resource("TMConcept.Engines.Helpers.tm3.js"));

    /// <summary>HyperFrames: <c>tm.js</c>, loaded after <c>window.INPUT</c> and before <c>scene.js</c>; defines <c>window.TM</c>.</summary>
    public static string HyperFramesScript => Script.Value;

    /// <summary>Remotion: <c>src/tm.tsx</c> (<c>import {tmColor, tmFont, TmTitle} from './tm';</c>).</summary>
    public static string RemotionHelpers => Remotion.Value;

    /// <summary>Revideo: <c>src/tm.ts</c> (<c>import {tmColor, tmFont} from './tm';</c>).</summary>
    public static string RevideoHelpers => Revideo.Value;

    /// <summary>
    /// Three.js (1 Dec 2026): <c>tm3.js</c>, loaded after three.js and before the model's file; defines <c>window.TM3</c> (the renderer, the
    /// camera, image planes, seeded randomness, palette colours, titles, the tested templates of the strict mode and the frame loop).
    /// </summary>
    public static string ThreeScript => Three.Value;

    /// <summary>An embedded helper file, with LF line endings and without the file's last line break (as the strings were before S7).</summary>
    private static string Resource(string name)
    {
        using var stream = typeof(TemplateHelpers).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException(name + " is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd('\n');
    }
}
