using TMConcept.Core.Tools;

namespace TMConcept.Core.Engines;

/// <summary>
/// A video engine: its own skeleton (the app's files) + the model's single code file, a local render with no GPU and no network, and an
/// install that runs only after the user agreed. Engines come from DI; the code never branches on the engine kind.
/// </summary>
public interface IVideoEngine
{
    /// <summary>Kind.</summary>
    EngineKind Kind { get; }

    /// <summary>
    /// What the app must know about this engine's code (S7 of the code layout report, B21): imports, required structure, how it shows an
    /// image, helpers, whether the app's drawer runs on it, what its install fetches. The checks and prompts read it instead of the kind.
    /// </summary>
    IEngineDialect Dialect { get; }

    /// <summary>Display name.</summary>
    string Name { get; }

    /// <summary>Shown as experimental.</summary>
    bool Experimental { get; }

    /// <summary>The user must accept a license before the install (Remotion).</summary>
    bool NeedsLicenseConsent { get; }

    /// <summary>The model's file inside the work folder.</summary>
    string CodeFile { get; }

    /// <summary>
    /// The contract the code model follows (English; part of the video code prompt). It names the input fields the code reads and never the
    /// caption: the code never draws the narration (with subtitles they are burned in afterwards, without them there is none on screen).
    /// </summary>
    string Contract { get; }

    /// <summary>Hand-written sample code (install check without a model). Like the model's code it never draws the caption.</summary>
    string SampleCode { get; }

    /// <summary>
    /// The app's own code for a video whose local code model failed the check after its repair (0.1.24): it shows each scene's image (or its
    /// visual idea) with gentle motion, in the template's colours when there is one. It passes the same checks as a model's code.
    /// </summary>
    string FallbackCode => SampleCode;

    /// <summary>
    /// The short usage guide put at the very start of the video code prompt for a model that runs on this computer (<paramref name="local"/>)
    /// or not (1 Dec 2026): Three.js free code gets the three.js guide (the contract, the allowed APIs, textures, performance limits and a tiny
    /// example) and its strict mode none (its contract alone says everything); HyperFrames gets the guide and its 3D layer only for a model
    /// that is not local, and only while the local three.js is installed. Empty = none.
    /// </summary>
    string GuideOf(bool local);

    /// <summary>
    /// How a code model writes this engine's code (1 Dec 2026): <see cref="EngineCodeMode.Templates"/> only for a model running on this
    /// computer (<paramref name="local"/>) on an engine with tested templates (Three.js); every other model writes free code.
    /// </summary>
    EngineCodeMode CodeMode(bool local);

    /// <summary>The contract the code model follows in <paramref name="mode"/> (<see cref="Contract"/> for free code).</summary>
    string ContractOf(EngineCodeMode mode);

    /// <summary>The engine as a video's record names it, with how its code was made when that differs between models (shown in the details).</summary>
    string RecordName(EngineCodeMode mode);

    /// <summary>Text key of the engine's short tag in the engine list ("default", "license", "experimental", "3D").</summary>
    string TagKey { get; }

    /// <summary>Text key of the note under the video code step for this engine and <paramref name="mode"/>.</summary>
    string NoteKey(EngineCodeMode mode);

    /// <summary>Install state (files only; starts no process, uses no network).</summary>
    EngineStatus Status();

    /// <summary>Installs packages and the browser. Network; only after the user agreed.</summary>
    Task InstallAsync(bool agreed, IProgress<ToolProgress>? progress, CancellationToken cancellationToken);

    /// <summary>Checks the code and writes skeleton + code + input into the work folder. A failed check writes nothing.</summary>
    void WriteProject(EngineRenderRequest request);

    /// <summary>Renders the silent video (after <see cref="WriteProject"/>).</summary>
    Task RenderAsync(EngineRenderRequest request, IProgress<EngineEvent>? progress, CancellationToken cancellationToken);
}
