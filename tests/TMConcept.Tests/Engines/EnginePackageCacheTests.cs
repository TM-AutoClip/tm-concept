using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using TMConcept.Core.Processes;
using TMConcept.Core.Tools;
using TMConcept.Engines.Engines;
using TMConcept.Tests.Storage;

namespace TMConcept.Tests.Engines;

/// <summary>
/// 0.1.37: npm's cache and the temporary files of an engine package stay inside the package's own folder (the storage page counts them, the
/// full delete takes them); before, npm's cache went to <c>%LOCALAPPDATA%\npm-cache</c> where nothing ever removed it.
/// </summary>
public sealed class EnginePackageCacheTests
{
    [Theory]
    [InlineData("remotion")]
    [InlineData("hyperframes")]
    [InlineData("revideo")]
    public void NpmsCacheAndTheTempFolderAreInsideThePackageFolder(string name)
    {
        using var paths = new TempPaths();
        var package = new EnginePackage(name, paths, null!, null!, NullLogger.Instance);
        var root = Path.Combine(paths.ToolsDirectory, "engines", name);

        package.Root.ShouldBe(root);
        package.NpmCache.ShouldBe(Path.Combine(root, "npm-cache"));
        package.TempFolder.ShouldBe(Path.Combine(root, "tmp"));

        var environment = package.PackageEnvironment();
        environment["npm_config_cache"].ShouldBe(Path.Combine(root, "npm-cache"));
        environment[EnginePackage.NpmCacheVariable].ShouldStartWith(paths.ToolsDirectory, Case.Insensitive, "never the user's own npm cache");
        environment["TEMP"].ShouldBe(Path.Combine(root, "tmp"));
        environment["TMP"].ShouldBe(Path.Combine(root, "tmp"));
        environment["NPM_CONFIG_UPDATE_NOTIFIER"].ShouldBe("false");
    }

    // 1 Dec 2026 (plan L7): npm's cache stayed for good after the install; it goes once the install succeeded, a failed one keeps it.
    [Fact]
    public async Task NpmsCacheIsDeletedAfterASuccessfulInstallOnly()
    {
        using var paths = new TempPaths();
        var node = Path.Combine(paths.ToolsDirectory, "node", "node.exe");
        var npm = Path.Combine(Path.GetDirectoryName(node)!, "node_modules", "npm", "bin", "npm-cli.js");
        Directory.CreateDirectory(Path.GetDirectoryName(npm)!);
        File.WriteAllText(node, "fake");
        File.WriteAllText(npm, "fake");
        var runner = new CacheWritingRunner();
        var package = new EnginePackage("hyperframes", paths, new NodeTools(node), runner, NullLogger.Instance);

        await package.InstallAsync(null, CancellationToken.None);

        runner.Runs.ShouldBe(1);
        Directory.Exists(package.NpmCache).ShouldBeFalse("deleted after the install");
        File.Exists(Path.Combine(package.Root, ".installed")).ShouldBeTrue();

        runner.ExitCode = 1;
        await Should.ThrowAsync<ToolInstallException>(() => package.InstallAsync(null, CancellationToken.None));
        Directory.Exists(package.NpmCache).ShouldBeTrue("a failed install leaves it for the next try");
    }

    /// <summary>Fills npm's cache as npm ci would and ends with <see cref="ExitCode"/>.</summary>
    private sealed class CacheWritingRunner : IProcessRunner
    {
        public int Runs { get; private set; }

        public int ExitCode { get; set; }

        public Task<ProcessResult> RunAsync(ProcessStart start, Action<string>? onLine, CancellationToken cancellationToken)
        {
            Runs++;
            var cache = start.Environment[EnginePackage.NpmCacheVariable];
            Directory.CreateDirectory(Path.Combine(cache, "_cacache"));
            File.WriteAllText(Path.Combine(cache, "_cacache", "index"), "x");
            return Task.FromResult(new ProcessResult(ExitCode, "npm"));
        }
    }

    private sealed class NodeTools(string node) : TMConcept.Tests.Speech.StatusOnlyTools
    {
        public override ToolStatus Status(ToolKind tool) =>
            tool == ToolKind.Node ? new ToolStatus(tool, true, "22", node, "app") : new ToolStatus(tool, false, string.Empty, string.Empty, string.Empty);
    }
}
