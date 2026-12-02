using Microsoft.Extensions.Logging;
using TMConcept.Core.Engines;
using TMConcept.Core.Paths;
using TMConcept.Core.Processes;
using TMConcept.Core.Tools;

namespace TMConcept.Engines.Engines;

/// <summary>
/// The local three.js (1 Dec 2026): the npm package "three" pinned in the Three.js engine's own package lock
/// (<c>&lt;tools&gt;/engines/threejs</c>, installed with <c>npm ci --ignore-scripts</c> after the user agreed, like every engine), read from its
/// <c>build</c> folder. Nothing is downloaded at render time: a render copies the two module files into its work folder and deletes them after.
/// </summary>
public sealed class ThreeLibrary(IAppPaths paths, IToolLocator tools, IProcessRunner runner, ILogger<ThreeLibrary> logger,
    ITemplateHelpers helpers) : ThreeLibraryBase
{
    /// <summary>The package folder's name (the Three.js engine's kind in lower case, like every engine's).</summary>
    public const string PackageName = "threejs";

    /// <summary>The build folder of three.js inside the package folder.</summary>
    public static readonly string BuildFolder = Path.Combine("node_modules", "three", "build");

    private readonly EnginePackage _package = new(PackageName, paths, tools, runner, logger);

    /// <summary>The file whose presence (with today's lock) means three.js is installed.</summary>
    public static string Probe => Path.Combine(BuildFolder, Files[0]);

    /// <inheritdoc />
    public override bool Ready => _package.Ready(Probe);

    /// <inheritdoc />
    public override string HelperScript => helpers.ThreeScript;

    /// <inheritdoc />
    public override void PlaceInto(string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        if (!Ready)
        {
            throw new EngineException("three.js is not installed (it comes with the Three.js engine, after a confirmation).") { Code = "missing" };
        }

        Directory.CreateDirectory(folder);
        foreach (var file in Files)
        {
            File.Copy(Path.Combine(_package.Root, BuildFolder, file), Path.Combine(folder, file), overwrite: true);
        }
    }
}
