using System.Text.RegularExpressions;

namespace TMConcept.Core.Engines;

/// <summary>
/// What the app must know about one engine's code (S7 of the code layout report, B21; one class per engine, the engine's own
/// <see cref="IVideoEngine.Dialect"/>): what it may import, the structure its skeleton calls, how it shows a scene image, the ready helpers
/// and template variables the code prompt names, whether the app's scene drawer runs on it, and what its install fetches. The checks, the
/// prompts and the components read it here, so nothing outside the engines branches on <see cref="EngineKind"/>.
/// </summary>
public interface IEngineDialect
{
    /// <summary>The engine.</summary>
    EngineKind Kind { get; }

    /// <summary>
    /// Allowed imports (exact name, or a prefix ending with '/'): the engine's packages, the skeleton's <c>./input</c> type and the app's
    /// template helpers <c>./tm</c>; empty = a plain script without imports or exports.
    /// </summary>
    IReadOnlyList<string> AllowedImports { get; }

    /// <summary>The structure the skeleton calls (the code must contain it).</summary>
    Regex RequiredExport { get; }

    /// <summary>How <see cref="RequiredExport"/> is told to a model and in a finding.</summary>
    string RequiredExportDescription { get; }

    /// <summary>Whether <paramref name="code"/> has the engine's way of putting a picture on screen (the image check, <see cref="ImageUseCheck"/>).</summary>
    bool ShowsPicture(string code);

    /// <summary>What a code that never shows its scene images is told to do (after <see cref="ImageUseCheck.FindingStart"/>).</summary>
    string ImageUseHint { get; }

    /// <summary>The ready helpers of the engine (app-owned files the code may use), as the template block of the code prompt names them.</summary>
    string HelperPrompt { get; }

    /// <summary>The words after "ONLY input.style.colors (…)" for an engine whose page also has the colours as CSS variables (empty = none).</summary>
    string ColourVariables { get; }

    /// <summary>The words after "it is already loaded" for an engine whose page sets the font itself (empty = none).</summary>
    string FontVariable { get; }

    /// <summary>The readable-text line of the template block when the template has the outline on.</summary>
    string ReadableTextLine { get; }

    /// <summary>The app's scene drawer (<c>plan.js</c>, a HyperFrames page) can draw this engine's videos.</summary>
    bool SupportsAppDrawer { get; }

    /// <summary>The engine renders with the shared browser (<c>tools/chrome</c>); false = only with its own copy inside its packages.</summary>
    bool UsesSharedBrowser { get; }

    /// <summary>About how much its packages download (shown in the confirmation; npm gives no size before the install).</summary>
    long PackageBytes { get; }

    /// <summary>
    /// The project folder the engine itself reads the scene images from, relative to the project (empty: the project's root, beside the
    /// code; "public": the folder the engine serves).
    /// </summary>
    string ImageFolder { get; }

    /// <summary>
    /// Puts the scene image <paramref name="file"/> into <paramref name="project"/> as <paramref name="name"/>: in the project's root (the
    /// app's own readers look there: the scene plan's image anchors, the frame check, the text backdrop) and, when the engine reads another
    /// folder (<see cref="ImageFolder"/>), there too. 1 Dec 2026 (plan "gelistirici-todo-concept-plani" L3): until then every image went into
    /// both places for every engine, so a HyperFrames version kept each picture twice in its source folder.
    /// </summary>
    void PlaceImage(string project, string file, string name);
}
