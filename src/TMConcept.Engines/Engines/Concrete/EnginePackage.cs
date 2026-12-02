using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Paths;
using TMConcept.Core.Processes;
using TMConcept.Core.Tools;
using TMConcept.Engines.Tools;

namespace TMConcept.Engines.Engines;

/// <summary>
/// The npm packages of an engine: package.json + package-lock.json (pinned, only registry.npmjs.org) and the app's scripts are embedded and
/// unpacked into <c>&lt;tools&gt;/engines/&lt;name&gt;</c>. Install = <c>npm ci --ignore-scripts</c> with the app's own Node (package install
/// scripts never run). A marker keeps the SHA-256 of the lock file the install was made with; a new app version with a new lock needs a
/// new install. 0.1.37: npm's cache is the package's own <c>npm-cache</c> folder (not <c>%LOCALAPPDATA%/npm-cache</c>), so the storage page
/// counts it and the full delete takes it; the package's <c>tmp</c> folder is deleted when an install or a Node script of it ends. 1 Dec 2026
/// (plan "gelistirici-todo-concept-plani" L7): the cache is deleted after a successful install, like the other install leftovers (§24); until
/// then it stayed for good next to the packages. The price: the install of a new lock downloads every package again.
/// </summary>
public sealed class EnginePackage(string name, IAppPaths paths, IToolLocator tools, IProcessRunner runner, ILogger logger) : IEnginePackage
{
    /// <summary>The name of npm's cache folder inside a package folder.</summary>
    public const string NpmCacheFolder = "npm-cache";

    /// <summary>The variable that moves npm's cache.</summary>
    public const string NpmCacheVariable = "npm_config_cache";

    private const string Marker = ".installed";
    private static readonly string[] FileNames = ["package.json", "package-lock.json", "render.mjs"];

    /// <summary>Package folder.</summary>
    public string Root => Path.Combine(paths.ToolsDirectory, Core.DiskSpace.LeftoverSweep.EnginesFolder, name);

    /// <summary>npm's cache of this package (inside <see cref="Root"/>).</summary>
    public string NpmCache => Path.Combine(Root, NpmCacheFolder);

    /// <summary>The temporary folder of an install or a Node script of this package (inside <see cref="Root"/>).</summary>
    public string TempFolder => Path.Combine(Root, Core.DiskSpace.LeftoverSweep.TempFolder);

    /// <summary>Embedded files (name → resource).</summary>
    public IReadOnlyDictionary<string, string> Files { get; } = FileNames
        .Select(f => (File: f, Resource: $"TMConcept.Packages.{name}.{f}"))
        .Where(x => typeof(EnginePackage).Assembly.GetManifestResourceInfo(x.Resource) is not null)
        .ToDictionary(x => x.File, x => x.Resource, StringComparer.Ordinal);

    /// <summary>SHA-256 of the embedded lock file.</summary>
    public string LockSha => Convert.ToHexStringLower(SHA256.HashData(Read(Files["package-lock.json"])));

    /// <summary>Whether the packages are installed with today's lock and <paramref name="relativeFile"/> exists.</summary>
    public bool Ready(string relativeFile)
    {
        var marker = Path.Combine(Root, Marker);
        return File.Exists(Path.Combine(Root, relativeFile)) && File.Exists(marker) && File.ReadAllText(marker).Trim() == LockSha
            && Files.All(f => Same(Path.Combine(Root, f.Key), f.Value));
    }

    /// <summary>Unpacks the embedded files (only those that differ). No network.</summary>
    public void Extract()
    {
        Directory.CreateDirectory(Root);
        foreach (var (file, resource) in Files)
        {
            var target = Path.Combine(Root, file);
            if (!Same(target, resource))
            {
                File.WriteAllBytes(target, Read(resource));
            }
        }
    }

    /// <summary>npm ci without install scripts. Network (registry.npmjs.org).</summary>
    public async Task InstallAsync(IProgress<ToolProgress>? progress, CancellationToken cancellationToken)
    {
        var node = tools.Require(ToolKind.Node);
        var npm = NpmCli(node) ?? throw new ToolInstallException("npm was not found next to Node.") { Code = "npm" };
        Extract();
        Directory.CreateDirectory(TempFolder);
        progress?.Report(new ToolProgress(0.05, "npm ci " + name));
        ProcessResult result;
        try
        {
            result = await runner.RunAsync(new ProcessStart(node, [npm, "ci", "--ignore-scripts", "--no-audit", "--no-fund", "--loglevel=error"], Root)
            {
                Environment = PackageEnvironment(),
            }, line => logger.LogDebug("npm {Engine}: {Line}", name, Short(line)), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            RemoveTemp();
        }

        if (result.ExitCode != 0)
        {
            throw new ToolInstallException($"npm ci failed ({result.ExitCode}): {Core.Processes.ChildOutput.Summary(result.LastLines)}") { Code = "npm" };
        }

        await File.WriteAllTextAsync(Path.Combine(Root, Marker), LockSha, cancellationToken).ConfigureAwait(false);
        RemoveNpmCache();
        logger.LogInformation("Engine packages {Engine} installed", name);
    }

    /// <summary>Runs a Node script of the package (browser installs and similar).</summary>
    public async Task<ProcessResult> RunNodeAsync(IReadOnlyList<string> arguments, Action<string>? onLine, CancellationToken cancellationToken)
    {
        var node = tools.Require(ToolKind.Node);
        Directory.CreateDirectory(TempFolder);
        try
        {
            return await runner.RunAsync(new ProcessStart(node, arguments, Root) { Environment = PackageEnvironment() }, onLine, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            RemoveTemp();
        }
    }

    /// <summary>The environment of this package's npm and Node runs: <see cref="Environment"/> on its <see cref="TempFolder"/>, npm's cache in <see cref="NpmCache"/>.</summary>
    public Dictionary<string, string> PackageEnvironment()
    {
        var environment = Environment(TempFolder);
        environment[NpmCacheVariable] = NpmCache;
        return environment;
    }

    /// <summary>The environment of engine processes: temp inside the folder, telemetry and update checks off.</summary>
    public static Dictionary<string, string> Environment(string temp) => new(StringComparer.Ordinal)
    {
        ["TEMP"] = temp,
        ["TMP"] = temp,
        ["TMPDIR"] = temp,
        ["DO_NOT_TRACK"] = "1",
        ["DISABLE_TELEMETRY"] = "true",
        ["HYPERFRAMES_NO_TELEMETRY"] = "1",
        ["HYPERFRAMES_NO_UPDATE_CHECK"] = "1",
        ["HYPERFRAMES_NO_OPTIONAL_INSTALL"] = "1",
        ["HYPERFRAMES_SKIP_SKILLS"] = "1",
        ["NPM_CONFIG_UPDATE_NOTIFIER"] = "false",
        ["NODE_OPTIONS"] = string.Empty,
    };

    /// <summary>One log line: short, single line (engine output is not trusted).</summary>
    public static string Short(string? text)
    {
        var line = (text ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
        return line.Length <= 400 ? line : line[..400] + "…";
    }

    /// <summary>npm's script next to a Node.js (the app's copy or a system one); null when there is none.</summary>
    public static string? NpmCli(string node)
    {
        var folder = Path.GetDirectoryName(node)!;
        string[] candidates =
        [
            Path.Combine(folder, "node_modules", "npm", "bin", "npm-cli.js"),
            Path.Combine(folder, "..", "lib", "node_modules", "npm", "bin", "npm-cli.js"),
        ];
        return candidates.Select(Path.GetFullPath).FirstOrDefault(File.Exists);
    }

    /// <summary>Deletes the package's tmp folder (what the run left there is of no use); a file still held stays for the start-up sweep.</summary>
    private void RemoveTemp()
    {
        try
        {
            if (Directory.Exists(TempFolder))
            {
                Directory.Delete(TempFolder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogDebug(ex, "The tmp folder of the engine packages {Engine} could not be deleted; the start-up sweep takes it", name);
        }
    }

    /// <summary>Deletes npm's cache of the package after a successful install; one that cannot be deleted now stays for the storage page.</summary>
    private void RemoveNpmCache()
    {
        try
        {
            if (Directory.Exists(NpmCache))
            {
                Directory.Delete(NpmCache, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogInformation("npm's cache of the engine packages {Engine} could not be deleted after the install ({Error})", name, ex.Message);
        }
    }

    private static byte[] Read(string resource)
    {
        using var stream = typeof(EnginePackage).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException("Embedded file is missing: " + resource);
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private static bool Same(string path, string resource) => File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(Read(resource));
}
