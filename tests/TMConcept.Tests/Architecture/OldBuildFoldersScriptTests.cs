using System.Diagnostics;
using Shouldly;

namespace TMConcept.Tests.Architecture;

/// <summary>
/// tools/lib/OldBuildFolders.ps1 (0.1.75; developer, 1 Dec 2026): tools/publish.ps1 deletes old build folders for good, keeping the newest
/// -KeepVersions (2) by [version], this run's folders and anything without exactly a version in its name. Pester is not installed, so the
/// script runs here in <c>pwsh -NoProfile</c> on a temporary folder.
/// </summary>
public sealed class OldBuildFoldersScriptTests
{
    private static string Script => Path.Combine(RepositoryFiles.Root, "tools", "lib", "OldBuildFolders.ps1");

    [Fact]
    public async Task TheNewestTwoThisRunAndUnversionedFoldersStayTheRestIsDeletedForGood()
    {
        var parent = TestFolders.New("build-folders-");
        string[] names =
        [
            "publish-0.1.9", "publish-0.1.10", "publish-0.1.99", "publish-0.1.100", "publish-0.1.101",
            "publish-yerel", "olcum-k01", "publish-0.1.10-test", "release-0.1.8",
        ];
        foreach (var name in names)
        {
            Directory.CreateDirectory(Path.Combine(parent, name, "inner"));
            File.WriteAllBytes(Path.Combine(parent, name, "inner", "file.bin"), new byte[2048]);
        }

        try
        {
            // This run built 0.1.9 (an old version again): its folder stays although it is not among the newest two.
            var output = await RunAsync(parent, "publish-", [Path.Combine(parent, "publish-0.1.9")], keep: 2);

            Directory.GetDirectories(parent).Select(Path.GetFileName).Order(StringComparer.Ordinal).ShouldBe(
                new[] { "olcum-k01", "publish-0.1.10-test", "publish-0.1.100", "publish-0.1.101", "publish-0.1.9", "publish-yerel", "release-0.1.8" }
                    .Order(StringComparer.Ordinal));
            output.ShouldContain("publish-0.1.10 ");
            output.ShouldContain("publish-0.1.99 ");
            output.ShouldContain("MB)");

            // Nothing of a deleted folder is left anywhere next to it (deleted, not moved aside).
            Directory.EnumerateFileSystemEntries(parent, "*0.1.99*", SearchOption.AllDirectories).ShouldBeEmpty();
        }
        finally
        {
            TestFolders.Delete(parent);
        }
    }

    [Fact]
    public async Task KeepVersionsKeepsThatMany()
    {
        var parent = TestFolders.New("build-folders-");
        foreach (var version in new[] { "0.1.97", "0.1.98", "0.1.99", "0.1.100" })
        {
            Directory.CreateDirectory(Path.Combine(parent, "release-" + version));
        }

        try
        {
            await RunAsync(parent, "release-", [], keep: 3);
            Directory.GetDirectories(parent).Select(Path.GetFileName).Order(StringComparer.Ordinal)
                .ShouldBe(new[] { "release-0.1.100", "release-0.1.98", "release-0.1.99" }.Order(StringComparer.Ordinal));
        }
        finally
        {
            TestFolders.Delete(parent);
        }
    }

    [Fact]
    public void ThePublishScriptUsesTheLibraryAndNoRecycleBin()
    {
        var publish = File.ReadAllText(Path.Combine(RepositoryFiles.Root, "tools", "publish.ps1"));
        var library = File.ReadAllText(Script);
        publish.ShouldContain("lib/OldBuildFolders.ps1");
        publish.ShouldContain("-KeepVersions $KeepVersions");
        foreach (var text in new[] { publish, library })
        {
            text.ShouldNotContain("VisualBasic", Case.Insensitive);
            text.ShouldNotContain("Recycle", Case.Insensitive);
            text.ShouldNotContain("left in place", Case.Insensitive);
        }

        library.ShouldContain("Remove-Item -LiteralPath $folder.FullName -Recurse -Force");
    }

    /// <summary>Runs Remove-OldBuildFolders in pwsh; returns its output (the test fails on a non-zero exit).</summary>
    private static async Task<string> RunAsync(string parent, string prefix, string[] current, int keep)
    {
        static string Quoted(string s) => "'" + s.Replace("'", "''", StringComparison.Ordinal) + "'";
        var currentList = current.Length == 0 ? "@()" : "@(" + string.Join(",", current.Select(Quoted)) + ")";
        var command = ". " + Quoted(Script) + "; Remove-OldBuildFolders -Parent " + Quoted(parent) + " -Prefix " + Quoted(prefix)
            + " -Current " + currentList + " -KeepVersions " + keep.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var info = new ProcessStartInfo("pwsh")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command", command })
        {
            info.ArgumentList.Add(argument);
        }

        using var process = Process.Start(info) ?? throw new InvalidOperationException("pwsh did not start");
        var token = TestContext.Current.CancellationToken;
        var error = process.StandardError.ReadToEndAsync(token);
        var output = await process.StandardOutput.ReadToEndAsync(token);
        await process.WaitForExitAsync(token);
        process.ExitCode.ShouldBe(0, await error);
        return output;
    }
}
