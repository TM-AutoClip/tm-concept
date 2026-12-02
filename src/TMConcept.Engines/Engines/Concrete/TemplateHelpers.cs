namespace TMConcept.Engines.Engines;

/// <summary>
/// The app's template helper files written into an engine project next to the model's code (the model cannot change them; the video code
/// prompt names what they offer, <see cref="Core.Engines.IEngineDialect.HelperPrompt"/>). They read everything from the input's <c>style</c>
/// (falling back to <c>theme</c> for a video without a template), so the same file serves every video. Ready helpers shorten the code a model
/// writes (fewer output tokens, which matters most for local models) and keep titles, colours and fonts the template's. Since S7 of the code
/// layout report (B21) they are real script files embedded in the assembly (<c>Engines/Files</c>), no longer JavaScript inside C# strings;
/// the text written is the same. A service from the container since 0.1.84 (it reads the embedded files once, cached for the process).
/// </summary>
public sealed class TemplateHelpers : ITemplateHelpers
{
    private static readonly Lazy<string> Script = new(() => Resource("TMConcept.Engines.Helpers.tm.js"));

    private static readonly Lazy<string> Remotion = new(() => Resource("TMConcept.Engines.Helpers.tm.tsx"));

    private static readonly Lazy<string> Revideo = new(() => Resource("TMConcept.Engines.Helpers.tm.ts"));

    private static readonly Lazy<string> Three = new(() => Resource("TMConcept.Engines.Helpers.tm3.js"));

    /// <inheritdoc />
    public string HyperFramesScript => Script.Value;

    /// <inheritdoc />
    public string RemotionHelpers => Remotion.Value;

    /// <inheritdoc />
    public string RevideoHelpers => Revideo.Value;

    /// <inheritdoc />
    public string ThreeScript => Three.Value;

    /// <summary>An embedded helper file, with LF line endings and without the file's last line break (as the strings were before S7).</summary>
    private static string Resource(string name)
    {
        using var stream = typeof(TemplateHelpers).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException(name + " is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd('\n');
    }
}
