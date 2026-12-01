using System.Diagnostics;
using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Components;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.DiskSpace;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Logging;
using TMConcept.Desktop.Paths;
using TMConcept.Desktop.Startup;
using TMConcept.Tests.Fakes;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// 2 Dec 2026, the developer could not use the app ("concept kullanamıyorum çünkü güncellenemiyor"): "Reinstall from scratch" stopped at
/// "Access to the path 'cpython-3.11-windows-x86_64-none' is denied" (uv's junction), the version was never recorded, and every start asked
/// again and downloaded YuE and PyTorch again. The update → component version → reinstall → start chain end to end, with fake components
/// and dialogs (nothing is downloaded) and the app's own permanent delete inside the test's folder.
/// </summary>
public sealed class ComponentRecoveryTests
{
    /// <summary>
    /// The root cause: uv keeps <c>cpython-3.11-…</c> as a junction to <c>cpython-3.11.18-…</c>; .NET's recursive delete refuses it. The app's
    /// delete removes the link itself, never follows it (a link out of the folder takes nothing outside with it), takes the read-only mark
    /// off files and folders, and reports the bytes it deleted.
    /// </summary>
    [Fact]
    public async Task TheDeleteTakesUvsJunctionAndReadOnlyFilesAndNeverFollowsALinkOut()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var h = new DesktopHarness();
        var python = Path.Combine(h.Paths.ToolsDirectory, "speech-py", "python");
        var real = Path.Combine(python, "cpython-3.11.18-windows-x86_64-none");
        Directory.CreateDirectory(Path.Combine(real, "Lib"));
        File.WriteAllText(Path.Combine(real, "python.exe"), "12345");
        File.WriteAllText(Path.Combine(real, "Lib", "os.py"), "123");
        File.SetAttributes(Path.Combine(real, "python.exe"), FileAttributes.ReadOnly);
        new DirectoryInfo(Path.Combine(real, "Lib")).Attributes |= FileAttributes.ReadOnly;
        Junction(Path.Combine(python, "cpython-3.11-windows-x86_64-none"), real);
        var outside = TestFolders.New("outside-");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "keep.txt"), "user file");
        Junction(Path.Combine(h.Paths.ToolsDirectory, "link-out"), outside);

        // What .NET's own recursive delete does with the same layout (the 0.1.80 failure), on a copy.
        var copy = Path.Combine(h.Paths.DataDirectory, "copy");
        Directory.CreateDirectory(Path.Combine(copy, "cpython-3.11.18-x"));
        File.WriteAllText(Path.Combine(copy, "cpython-3.11.18-x", "a.txt"), "x");
        Junction(Path.Combine(copy, "cpython-3.11-x"), Path.Combine(copy, "cpython-3.11.18-x"));
        var dotnet = Record.Exception(() => Directory.Delete(copy, recursive: true));

        var reported = new List<long>();
        await h.Get<PermanentDiscard>().DiscardAsync(h.Paths.ToolsDirectory, new SyncProgress(reported.Add), CancellationToken.None);

        Directory.Exists(h.Paths.ToolsDirectory).ShouldBeFalse("everything went, the junction included");
        File.ReadAllText(Path.Combine(outside, "keep.txt")).ShouldBe("user file", "a link is never followed");
        reported.ShouldNotBeEmpty();
        reported[^1].ShouldBe(8, "the bytes of the two files, each counted once (the junction adds nothing)");
        dotnet.ShouldNotBeNull("the 0.1.80 failure on .NET 10; once .NET deletes a junction itself this check can go")
            .ShouldBeOfType<UnauthorizedAccessException>().Message.ShouldContain("cpython-3.11-x");
        await h.Get<PermanentDiscard>().DiscardAsync(copy, CancellationToken.None);

        Directory.Exists(copy).ShouldBeFalse();
    }

    /// <summary>
    /// A file a program keeps open: everything else is deleted, the passes wait for it, then the error names the file and the program that
    /// holds it (here this test process), so the user knows what to close.
    /// </summary>
    [Fact]
    public async Task AFileHeldOpenIsNamedWithTheProgramThatHoldsItAndTheRestIsDeleted()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var h = new DesktopHarness();
        var env = Path.Combine(h.Paths.ToolsDirectory, "speech-py", "env-yue");
        Directory.CreateDirectory(env);
        File.WriteAllText(Path.Combine(env, "free.txt"), "free");
        var held = Path.Combine(env, "torch_cuda.dll");
        File.WriteAllText(held, "held");

        IOException error;
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            error = await Should.ThrowAsync<IOException>(() => h.Get<PermanentDiscard>().DiscardAsync(h.Paths.ToolsDirectory, CancellationToken.None));
        }

        error.Message.ShouldContain("torch_cuda.dll");
        error.Message.ShouldContain("pid " + Environment.ProcessId, Case.Insensitive, "the Restart Manager names the holder");
        File.Exists(Path.Combine(env, "free.txt")).ShouldBeFalse("one file in use does not stop the rest");
        await h.Get<PermanentDiscard>().DiscardAsync(h.Paths.ToolsDirectory, CancellationToken.None);
        Directory.Exists(h.Paths.ToolsDirectory).ShouldBeFalse("once it is let go, the next try takes it");
    }

    /// <summary>
    /// The developer's loop: 0.1.57 → 0.1.80, "Reinstall", the delete fails half way. The next start finishes the install (one confirmation,
    /// the install window) and, since every component was then installed by this version, records the version without asking again; the
    /// start after that does nothing at all.
    /// </summary>
    [AvaloniaFact]
    public async Task AFailedDeleteNeverLoopsTheNextStartFinishesOnceAndTheQuestionDoesNotComeBack()
    {
        var current = AppIdentity.ShortVersion;
        var (h, used, _, dialog, discard, confirm) = VersionChangeTests.Setup(UpdateChoice.Reinstall);
        using (h)
        {
            h.Get<UiPreferencesFile>().Change(p => p.LastVersion = "0.1.57");
            var fails = 1;
            discard.FailWhen = p => p == h.Paths.ToolsDirectory && fails-- > 0;

            await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);

            dialog.Asked.ShouldBe([("0.1.57", current)]);
            used.Installs.ShouldBe(0, "nothing is downloaded onto files that could not go");
            h.Get<IInstallJournal>().Unfinished().ShouldBe([used.Code]);
            h.Get<UiPreferencesFile>().Read().LastVersion.ShouldBe("0.1.57");

            // The next start: what is left of the component goes, its download is confirmed once and installed.
            File.WriteAllText(Path.Combine(used.Folder!, "model.part"), "half");
            used.OnInstall = () => Directory.Exists(used.Folder!).ShouldBeFalse("the leftovers went before the download");
            (await h.Get<InstallResume>().RunAsync(CancellationToken.None)).ShouldNotBeNull().Ready.ShouldBeTrue();
            await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);

            used.Installs.ShouldBe(1);
            confirm.Asked.Count.ShouldBe(1, "one confirmation for the download, no second question");
            dialog.Asked.Count.ShouldBe(1, "every component was installed by this version: the question does not come back");
            h.Get<UiPreferencesFile>().Read().LastVersion.ShouldBe(current);
            h.Get<IInstallRecord>().List().Single(r => r.Code == used.Code).AppVersion.ShouldBe(current);

            // The start after that: nothing to resume, nothing to ask, nothing downloaded.
            (await h.Get<InstallResume>().RunAsync(CancellationToken.None)).ShouldBeNull();
            await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);
            (used.Installs, dialog.Asked.Count, confirm.Asked.Count).ShouldBe((1, 1, 1));
        }
    }

    /// <summary>A reinstall that went through records the components and the version: the next start asks nothing and downloads nothing.</summary>
    [AvaloniaFact]
    public async Task ASuccessfulReinstallRecordsTheVersionAndTheNextStartIsQuiet()
    {
        var current = AppIdentity.ShortVersion;
        var (h, used, _, dialog, discard, _) = VersionChangeTests.Setup(UpdateChoice.Reinstall);
        using (h)
        {
            h.Get<UiPreferencesFile>().Change(p => p.LastVersion = "0.1.57");

            await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);
            (await h.Get<InstallResume>().RunAsync(CancellationToken.None)).ShouldBeNull();
            await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);

            discard.Discarded.ShouldBe([h.Paths.ToolsDirectory]);
            used.Installs.ShouldBe(1);
            dialog.Asked.Count.ShouldBe(1);
            h.Get<UiPreferencesFile>().Read().LastVersion.ShouldBe(current);
            h.Get<IInstallRecord>().List().Single(r => r.Code == used.Code).AppVersion.ShouldBe(current);
        }
    }

    /// <summary>
    /// The app closed in the middle of an install: the next start deletes the half-finished files (a <c>.part</c>) and installs once; the
    /// start after that resumes nothing; a component that an earlier version installed and that was not part of it keeps the question.
    /// </summary>
    [AvaloniaFact]
    public async Task AnInterruptedInstallResumesOnceAndCleansItsLeftovers()
    {
        var current = AppIdentity.ShortVersion;
        var (h, used, other, dialog, _, _) = VersionChangeTests.Setup(UpdateChoice.Later);
        using (h)
        {
            other.Folder = Path.Combine(h.Paths.ToolsDirectory, "node", "22");
            Directory.CreateDirectory(other.Folder);
            File.WriteAllText(Path.Combine(other.Folder, "node.exe"), "from 0.1.57");
            other.Ready = true;
            h.Get<IInstallRecord>().Installed(other.Code, "0.1.57");
            h.Get<IInstallJournal>().Begin([used.Code]);
            File.WriteAllText(Path.Combine(used.Folder!, "weights.safetensors.part"), "half");
            used.OnInstall = () => File.Exists(Path.Combine(used.Folder!, "weights.safetensors.part")).ShouldBeFalse();

            (await h.Get<InstallResume>().RunAsync(CancellationToken.None)).ShouldNotBeNull().Ready.ShouldBeTrue();
            (await h.Get<InstallResume>().RunAsync(CancellationToken.None)).ShouldBeNull("it resumes once");
            await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);

            used.Installs.ShouldBe(1);
            dialog.Asked.Count.ShouldBe(1, "node was installed by 0.1.57: it still deserves the question");
        }
    }

    /// <summary>
    /// 2 Dec 2026 review, the loop with two components: Cancel pressed while "Reinstall from scratch" deletes, after the first component's
    /// files went and before the walk reached the second. The window says the delete stopped, the journal keeps both, the version is not
    /// recorded. The next start downloads only the deleted one; the survivor, ready with this version's files, is recorded with this version,
    /// so the question is asked once and nothing is downloaded twice.
    /// </summary>
    [AvaloniaFact]
    public async Task ACancelledDeleteOfTwoComponentsAsksOnceAndDownloadsOnlyWhatWentAtTheNextStart()
    {
        var current = AppIdentity.ShortVersion;
        var window = new FakeInstallDialog();
        var (h, used, other, dialog, _, confirm) = VersionChangeTests.Setup(UpdateChoice.Reinstall, s => s.AddSingleton<IInstallDialog>(window));
        using (h)
        {
            Survivor(h, used, other);
            window.Before = m =>
            {
                if (m.Steps.All(s => s.Code != ComponentReinstaller.DeleteStep))
                {
                    return false;
                }

                // The walk took the first component, then Cancel.
                Directory.Delete(used.Folder!, recursive: true);
                used.Ready = false;
                return true;
            };

            await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);

            var line = h.Get<Localizer>().Format("components.reinstall.delete_cancelled", h.Get<ComponentReinstaller>().Location());
            var delete = window.Models.ShouldHaveSingleItem("only the delete window: nothing is downloaded after a cancelled delete");
            delete.Steps.Single().State.ShouldBe(ComponentStepState.Failed);
            delete.Steps.Single().Detail.ShouldBe(line);
            h.Get<IInstallJournal>().Unfinished().ShouldBe([used.Code, other.Code], "the journal keeps both");
            h.Get<UiPreferencesFile>().Read().LastVersion.ShouldBe("0.1.57");
            Directory.Exists(other.Folder!).ShouldBeTrue("the walk never reached it");

            await NextStartsAsync(h, current);

            (used.Installs, other.Installs).ShouldBe((1, 0), "only what was deleted is downloaded");
            confirm.Asked.Count.ShouldBe(1);
            dialog.Asked.Count.ShouldBe(1, "the question is asked once");
            h.Get<UiPreferencesFile>().Read().LastVersion.ShouldBe(current);
            h.Get<IInstallRecord>().List().Select(r => (r.Code, r.AppVersion)).ShouldBe([(used.Code, current), (other.Code, current)], ignoreOrder: true);
        }
    }

    /// <summary>
    /// The same with a delete that fails (a file in use): the window keeps the failure with its reason on screen, and the next start ends the
    /// loop the same way.
    /// </summary>
    [AvaloniaFact]
    public async Task AFailedDeleteOfTwoComponentsIsShownInTheWindowAndTheNextStartEndsTheLoop()
    {
        var current = AppIdentity.ShortVersion;
        var window = new FakeInstallDialog();
        var (h, used, other, dialog, discard, confirm) = VersionChangeTests.Setup(UpdateChoice.Reinstall, s => s.AddSingleton<IInstallDialog>(window));
        using (h)
        {
            Survivor(h, used, other);
            var fails = 1;
            discard.FailWhen = p =>
            {
                if (p != h.Paths.ToolsDirectory || fails-- <= 0)
                {
                    return false;
                }

                Directory.Delete(used.Folder!, recursive: true);
                used.Ready = false;
                return true;
            };

            await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);

            var delete = window.Models.ShouldHaveSingleItem();
            delete.Steps.Single().State.ShouldBe(ComponentStepState.Failed);
            delete.Steps.Single().Detail.ShouldContain("being used by another process");
            delete.Error.ShouldBe(delete.Steps.Single().Detail, "the failure stays on screen until the window is closed");
            h.Get<IInstallJournal>().Unfinished().ShouldBe([used.Code, other.Code]);
            h.Get<UiPreferencesFile>().Read().LastVersion.ShouldBe("0.1.57");

            await NextStartsAsync(h, current);

            (used.Installs, other.Installs).ShouldBe((1, 0));
            (dialog.Asked.Count, confirm.Asked.Count).ShouldBe((1, 1));
            h.Get<UiPreferencesFile>().Read().LastVersion.ShouldBe(current);
        }
    }

    /// <summary>Two components installed by 0.1.57 and ready; the app last ran as 0.1.57.</summary>
    private static void Survivor(DesktopHarness h, FakeComponent used, FakeComponent other)
    {
        used.Ready = true;
        other.Folder = Path.Combine(h.Paths.ToolsDirectory, "node", "22");
        Directory.CreateDirectory(other.Folder);
        File.WriteAllText(Path.Combine(other.Folder, "node.exe"), "from 0.1.57");
        other.Ready = true;
        h.Get<IInstallRecord>().Installed(used.Code, "0.1.57");
        h.Get<IInstallRecord>().Installed(other.Code, "0.1.57");
        h.Get<UiPreferencesFile>().Change(p => p.LastVersion = "0.1.57");
    }

    /// <summary>Two next starts: the first resumes the journal and checks the version, the second must find nothing to do.</summary>
    private static async Task NextStartsAsync(DesktopHarness h, string current)
    {
        (await h.Get<InstallResume>().RunAsync(CancellationToken.None)).ShouldNotBeNull().Ready.ShouldBeTrue();
        await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);
        h.Get<IInstallJournal>().Unfinished().ShouldBeEmpty();
        (await h.Get<InstallResume>().RunAsync(CancellationToken.None)).ShouldBeNull("nothing left to resume");
        await h.Get<VersionCheck>().RunAsync(current, CancellationToken.None);
    }

    /// <summary>
    /// 2 Dec 2026 review: a delete of many files reports its progress at most every <see cref="PermanentDiscard.ReportEvery"/> (one report per
    /// file flooded the UI thread's queue), and the last report is the whole count.
    /// </summary>
    [Fact]
    public async Task TheDeleteReportsItsProgressThrottledAndEndsWithTheWholeCount()
    {
        using var h = new DesktopHarness();
        var folder = Path.Combine(h.Paths.ToolsDirectory, "many");
        Directory.CreateDirectory(folder);
        const int files = 600;
        for (var i = 0; i < files; i++)
        {
            File.WriteAllText(Path.Combine(folder, i + ".bin"), "ab");
        }

        var reported = new List<long>();
        var watch = Stopwatch.StartNew();
        await h.Get<PermanentDiscard>().DiscardAsync(h.Paths.ToolsDirectory, new SyncProgress(reported.Add), CancellationToken.None);
        watch.Stop();

        Directory.Exists(h.Paths.ToolsDirectory).ShouldBeFalse();
        reported[^1].ShouldBe(files * 2);
        reported.Count.ShouldBeLessThanOrEqualTo((int)(watch.Elapsed / PermanentDiscard.ReportEvery) + 2, "not one report per file");
        reported.ShouldBe(reported.Order().Distinct().ToList(), "each report is a new, larger count");
    }

    /// <summary>Makes a junction the way uv does on Windows (no rights needed, unlike a symbolic link).</summary>
    private static void Junction(string link, string target)
    {
        var start = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        foreach (var argument in new[] { "/c", "mklink", "/J", link, target })
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        process.ExitCode.ShouldBe(0);
        new DirectoryInfo(link).Attributes.HasFlag(FileAttributes.ReparsePoint).ShouldBeTrue();
    }

    /// <summary>A progress that reports at once (no synchronisation context in between).</summary>
    private sealed class SyncProgress(Action<long> report) : IProgress<long>
    {
        public void Report(long value) => report(value);
    }
}
