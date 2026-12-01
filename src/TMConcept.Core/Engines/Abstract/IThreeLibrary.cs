namespace TMConcept.Core.Engines;

/// <summary>
/// The local three.js (1 Dec 2026, the developer: Three.js in the code engines; MIT, pinned npm package, installed as the Three.js engine's
/// component, never a CDN): whether it is there, the short usage guide the code prompt starts with, and its files copied into a render's work
/// folder for the render only. Used by the Three.js engine and by HyperFrames, whose files may add a 3D layer while it is installed.
/// </summary>
public interface IThreeLibrary
{
    /// <summary>The pinned three.js version (npm).</summary>
    string Version { get; }

    /// <summary>Whether three.js is installed (files only; no process, no network).</summary>
    bool Ready { get; }

    /// <summary>
    /// The short usage guide ("kısa kullanım metni") put at the start of the code prompt: the frame contract, the allowed APIs, textures,
    /// performance limits and a tiny example (English, like every code prompt).
    /// </summary>
    string Guide { get; }

    /// <summary>The page lines that load three.js as the global <c>THREE</c> and the app's <c>TM3</c> helpers before the model's file.</summary>
    string PageScripts(string codeFile);

    /// <summary>The app's helper file (<c>tm3.js</c>: <c>window.TM3</c>), written next to the model's code.</summary>
    string HelperScript { get; }

    /// <summary>The helper file's name in the work folder.</summary>
    string HelperFile { get; }

    /// <summary>Copies the three.js files into <paramref name="folder"/> (a render's work folder); throws when three.js is not installed.</summary>
    void PlaceInto(string folder);

    /// <summary>
    /// Deletes the copied three.js files from <paramref name="folder"/> after the render, for good (intermediate files, 1 Dec 2026 rule: not
    /// the recycle bin); they come again from the package for the next render.
    /// </summary>
    void RemoveFrom(string folder);
}
