using System.IO.Compression;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Logging;
using TMConcept.Desktop.Os;
using TMConcept.Desktop.Reports;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.ViewModels;
using TMConcept.Desktop.Views;

namespace TMConcept.Tests.Desktop;

/// <summary>"Report a problem": the zip holds only the kept log files (scrubbed) and system.txt; the issue address; nothing opens a browser.</summary>
public sealed class ReportTests
{
    [Fact]
    public async Task TheZipHoldsOnlyTheKeptLogFilesScrubbedAndSystemTxt()
    {
        using var h = new DesktopHarness();
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var logs = h.Paths.LogDirectory;
        Append(Path.Combine(logs, LogFileName.For(LogRules.AppKind, today)),
            "opened " + Path.Combine(home, "Videos", "a.mp4") + " for someone@example.org with Authorization: Bearer abcdefgh12345678");
        Append(Path.Combine(logs, LogFileName.For(LogRules.SpeechWorkerKind, today)), "spoke");
        Append(Path.Combine(logs, LogFileName.For(LogRules.AppKind, today.AddDays(-6))), "six days ago");
        Append(Path.Combine(logs, LogFileName.For(LogRules.AppKind, today.AddDays(-8))), "eight days ago");
        Append(Path.Combine(logs, "notes.txt"), "not a log");
        File.WriteAllText(Path.Combine(h.Paths.DataDirectory, "concept.db"), "database");

        var zip = await h.Get<IProblemReport>().CreateAsync(CancellationToken.None);

        Path.GetDirectoryName(zip).ShouldBe(h.Paths.ReportDirectory);
        Path.GetFileName(zip).ShouldMatch(@"^tm-concept-logs-\d{8}-\d{4}\.zip$");
        using var archive = ZipFile.OpenRead(zip);
        archive.Entries.Select(e => e.FullName).Order(StringComparer.Ordinal).ShouldBe(new[]
        {
            "logs/" + LogFileName.For(LogRules.AppKind, today.AddDays(-6)),
            "logs/" + LogFileName.For(LogRules.AppKind, today),
            "logs/" + LogFileName.For(LogRules.SpeechWorkerKind, today),
            ReportRules.SystemFile,
        }.Order(StringComparer.Ordinal));
        var all = string.Join('\n', archive.Entries.Select(Read));
        all.ShouldContain("six days ago");
        all.ShouldNotContain("eight days ago");
        all.ShouldNotContain("database");
        all.ShouldNotContain(home, Case.Insensitive);
        all.ShouldNotContain(h.Paths.DataDirectory, Case.Insensitive);
        all.ShouldNotContain("someone@example.org");
        all.ShouldNotContain("abcdefgh12345678");
        all.ShouldContain("~" + Path.DirectorySeparatorChar + "Videos");

        var system = Read(archive.GetEntry(ReportRules.SystemFile)!);
        system.ShouldContain("App: TM Concept ");
        system.ShouldContain("OS: ");
        system.ShouldContain("Architecture: ");
        system.ShouldContain(".NET: ");
        system.ShouldContain("Interface language: ");
        system.ShouldContain("Drawing: ");
        system.ShouldContain("Data folder: portable");
        system.ShouldContain("  Node: ");
        system.ShouldContain("Remotion: ");
        system.ShouldContain("Names masked by value: no");
        system.ShouldContain("Scanned pages:");
        system.ShouldContain("PDF renderer (PDFium ");
        system.ShouldContain("OCR graphics card runtime (ONNX Runtime DirectML ");
        system.ShouldContain("Text recognition: Automatic");
        system.ShouldContain("Local OCR reads on: the processor", Case.Sensitive, "the DirectML runtime is not installed in a test");
    }

    // 0.1.77 G8: the kept unreadable model answers go into the zip, scrubbed like the logs.
    [Fact]
    public async Task TheZipHoldsTheKeptUnreadableAnswersScrubbed()
    {
        using var h = new DesktopHarness();
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        h.Get<TMConcept.Core.Diagnostics.IFailedAnswerLog>().Keep("Scene plan (attempt 1)",
            "Here is the plan {\"scenes\": [ cut, read from " + Path.Combine(home, "notes.txt") + " with Authorization: Bearer abcdefgh12345678");

        var zip = await h.Get<IProblemReport>().CreateAsync(CancellationToken.None);

        using var archive = ZipFile.OpenRead(zip);
        var entry = archive.Entries.Where(e => e.FullName.StartsWith("logs/failed-answers/answer-", StringComparison.Ordinal)).ShouldHaveSingleItem();
        var text = Read(entry);
        text.ShouldContain("Work: Scene plan (attempt 1)");
        text.ShouldContain("Here is the plan {\"scenes\": [ cut");
        text.ShouldNotContain(home, Case.Insensitive);
        text.ShouldNotContain("abcdefgh12345678");
        Read(archive.GetEntry(ReportRules.SystemFile)!).ShouldContain("Unreadable model answers: 1");
    }

    [AvaloniaFact]
    public async Task ProfileNamesAndTitlesOfTheDatabaseAndLibraryFolderNamesAreMaskedInTheZip()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        var profile = new Profile { Name = "Byzantium Chronicles", ContentLanguage = ContentLanguages.English, ConceptText = "x" };
        await h.Get<IProfileStore>().SaveAsync(profile, CancellationToken.None);
        await h.Get<IConceptStore>().AddAsync([new Concept { ProfileId = profile.Id, Title = "Greek fire: the secret", Summary = "s", Content = "c", Language = "en" }],
            CancellationToken.None);
        var today = DateOnly.FromDateTime(DateTime.Now);

        // Yesterday's file has names in its activity lines; an exception message names a library folder.
        Append(Path.Combine(h.Paths.LogDirectory, LogFileName.For(LogRules.AppKind, today.AddDays(-1))),
            "Activity: Profile \"Byzantium Chronicles\" created. Video \"Greek fire: the secret\" ready.");
        Append(Path.Combine(h.Paths.LogDirectory, LogFileName.For(LogRules.AppKind, today)), "Could not delete '"
            + Path.Combine(h.Paths.LibraryDirectory, "Byzantium Chronicles", "2026-11-06-1-Greek fire the secret", "video.mp4") + "': in use");

        var zip = await h.Get<IProblemReport>().CreateAsync(CancellationToken.None);

        using var archive = ZipFile.OpenRead(zip);
        var all = string.Join('\n', archive.Entries.Select(Read));
        all.ShouldNotContain("Byzantium", Case.Insensitive);
        all.ShouldNotContain("Greek fire", Case.Insensitive);
        all.ShouldContain("Profile \"<name>\" created");
        all.ShouldContain("'<library>" + Path.DirectorySeparatorChar + "<profile>" + Path.DirectorySeparatorChar + "<folder>" + Path.DirectorySeparatorChar + "video.mp4'");
        all.ShouldContain("Names masked by value: yes");
    }

    [Fact]
    public async Task OnlyTheNewestFiveZipsAreKept()
    {
        using var h = new DesktopHarness();
        Directory.CreateDirectory(h.Paths.ReportDirectory);
        for (var day = 1; day <= 7; day++)
        {
            File.WriteAllText(Path.Combine(h.Paths.ReportDirectory, $"tm-concept-logs-202601{day:00}-1200.zip"), "old");
        }

        File.WriteAllText(Path.Combine(h.Paths.ReportDirectory, "keep-me.zip"), "not ours");
        var zip = await h.Get<IProblemReport>().CreateAsync(CancellationToken.None);

        var left = Directory.EnumerateFiles(h.Paths.ReportDirectory, "tm-concept-logs-*.zip").Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList();
        left.Count.ShouldBe(5);
        left.ShouldContain(Path.GetFileName(zip));
        left.ShouldNotContain("tm-concept-logs-20260103-1200.zip");
        File.Exists(Path.Combine(h.Paths.ReportDirectory, "keep-me.zip")).ShouldBeTrue();
    }

    [Fact]
    public void TheIssueAddressIsEscapedAndShort()
    {
        var address = IssueLink.Build([("version", "0.1.4+abc def"), ("os", "Windows & Co #1 İ"), ("architecture", new string('x', 20_000)), ("empty", " ")]);

        var text = address.AbsoluteUri;
        text.ShouldStartWith("https://github.com/TM-AutoClip/tm-concept/issues/new?template=bug_report.yml&");
        text.ShouldContain("version=0.1.4%2Babc%20def");
        text.ShouldContain("os=Windows%20%26%20Co%20%231%20%C4%B0");
        text.ShouldEndWith("&architecture=" + new string('x', ReportRules.MaxFieldLength));
        text.ShouldNotContain("empty=");
        text.Length.ShouldBeLessThan(ReportRules.MaxAddressLength);

        var own = IssueLink.ForThisProgram().AbsoluteUri;
        own.ShouldContain("&version=" + Uri.EscapeDataString(AppIdentity.Version));
        own.ShouldContain("&os=");
        own.ShouldContain("&architecture=");
    }

    [Fact]
    public async Task TheButtonsPrepareRevealOpenTheFormAndNeverSendAnything()
    {
        var launcher = new FakeLauncher();
        using var h = new DesktopHarness(s => s.AddSingleton<IShellLauncher>(launcher));
        var model = h.Get<ReportProblemViewModel>();

        await model.PrepareLogsCommand.ExecuteAsync(null);
        File.Exists(model.ZipPath).ShouldBeTrue();
        launcher.Revealed.ShouldBe(new[] { model.ZipPath });
        model.Status.ShouldContain(Path.GetFileName(model.ZipPath));

        await model.ReportOnGitHubCommand.ExecuteAsync(null);
        launcher.Opened.Single().ShouldBe(IssueLink.ForThisProgram());
        launcher.Opened.Single().Host.ShouldBe("github.com");
        model.HasStatus.ShouldBeTrue();

        // 1 Dec 2026 (plan G9): the log folder opens beside the report, nothing is sent either.
        model.OpenLogFolderCommand.Execute(null);
        launcher.OpenedPaths.ShouldBe(new[] { h.Paths.LogDirectory });
        Directory.Exists(h.Paths.LogDirectory).ShouldBeTrue();
        launcher.Opened.Count.ShouldBe(1);
    }

    [AvaloniaFact]
    public async Task TheMainWindowHasTheReportButton()
    {
        using var h = new DesktopHarness();
        await FirstRunTests.CreateAsync(h);
        await h.Get<IAppSession>().LoadAsync(CancellationToken.None);
        var shell = h.Get<ShellViewModel>();
        var window = new MainWindow { DataContext = shell };
        window.Show();
        var button = window.FindControl<Button>("ReportProblemButton");
        button.ShouldNotBeNull();
        button.Command.ShouldBe(shell.ReportProblemCommand);
        window.Close();
    }

    private static void Append(string file, string line)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        using var stream = new FileStream(file, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        using var writer = new StreamWriter(stream);
        writer.WriteLine(line);
    }

    private static string Read(ZipArchiveEntry entry)
    {
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }

    /// <summary>Records what would have been opened; opens nothing.</summary>
    private sealed class FakeLauncher : IShellLauncher
    {
        public List<Uri> Opened { get; } = [];

        public List<string> Revealed { get; } = [];

        public void Open(Uri address) => Opened.Add(address);

        public List<string> OpenedPaths { get; } = [];

        public void OpenPath(string path) => OpenedPaths.Add(path);

        public void Reveal(string file) => Revealed.Add(file);
    }
}
