using System.Reflection.PortableExecutable;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shouldly;
using TMConcept.Core.Diagnostics;
using TMConcept.Core.Paths;
using TMConcept.Desktop.Diagnostics;
using TMConcept.Desktop.Logging;

namespace TMConcept.Tests.Desktop;

/// <summary>
/// 0.1.77 (plan "gece-plani-1-aralik-concept"): the log folder holds at most 12 MB and 7 days all together, the oldest file going for good;
/// a crash record is always written; the unreadable model answers are kept masked, at most 20; the assemblies carry their symbols, so a
/// stack trace has file:line.
/// </summary>
public sealed class LogLimitTests : IDisposable
{
    private const long Megabyte = 1024 * 1024;
    private readonly string _folder = Path.Combine(TestFolders.Root, "loglimit-" + Guid.NewGuid().ToString("N"));

    public LogLimitTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Windows may still hold a file for a moment; the temp folder is cleaned later.
        }
    }

    [Fact]
    public void TheDayLimitIsAQuarterOfTheTotalWithItsReserveInside()
    {
        LogRules.MaxTotalBytes.ShouldBe(12 * Megabyte);
        LogRules.KeepDays.ShouldBe(7);
        (LogRules.MaxFileBytes + LogRules.WarningReserveBytes).ShouldBe(LogRules.MaxDayBytes);
        (LogRules.MaxDayBytes * LogRules.Kinds.Count).ShouldBeLessThanOrEqualTo(LogRules.MaxTotalBytes / 2,
            "today's files of both processes leave half of the total to the older days");
    }

    [Fact]
    public void SixteenMegabytesOfLogsAreTrimmedToTwelveAtStartOldestFirstAndACrashIsStillWritten()
    {
        var clock = Clock(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        var today = new DateOnly(2026, 12, 1);
        // Six older days of both processes: 16 MB all together, every file within the 7 days.
        var files = new List<string>();
        for (var day = 1; day <= 4; day++)
        {
            files.Add(Write(LogFileName.For(LogRules.AppKind, today.AddDays(-day)), 3 * Megabyte));
            files.Add(Write(LogFileName.For(LogRules.SpeechWorkerKind, today.AddDays(-day)), Megabyte));
        }

        File.WriteAllText(Path.Combine(_folder, "notes.txt"), new string('n', 1000));
        Total().ShouldBe(16 * Megabyte);

        using (var provider = new FileLoggerProvider(_folder, LogRules.AppKind, clock, LogScrubber.ForCurrentUser))
        {
            provider.CreateLogger("Crash").LogCritical(new InvalidOperationException("boom"), "the crash after the trim");
        }

        Total().ShouldBeLessThanOrEqualTo(12 * Megabyte);
        File.Exists(Path.Combine(_folder, LogFileName.For(LogRules.AppKind, today.AddDays(-4)))).ShouldBeFalse("the oldest day goes first");
        File.Exists(Path.Combine(_folder, LogFileName.For(LogRules.SpeechWorkerKind, today.AddDays(-4)))).ShouldBeFalse();
        File.Exists(Path.Combine(_folder, LogFileName.For(LogRules.AppKind, today.AddDays(-1)))).ShouldBeTrue("the newest days stay");
        File.Exists(Path.Combine(_folder, "notes.txt")).ShouldBeTrue("a file of another name is never touched");
        ReadShared(Path.Combine(_folder, LogFileName.For(LogRules.AppKind, today))).ShouldContain("[Critical] Crash: the crash after the trim");
    }

    [Fact]
    public void TheTotalIsCheckedAgainWhileTheProgramWrites()
    {
        var clock = Clock(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        var today = new DateOnly(2026, 12, 1);
        var yesterday = Write(LogFileName.For(LogRules.SpeechWorkerKind, today.AddDays(-1)), 100 * 1024);
        using var provider = new FileLoggerProvider(_folder, LogRules.AppKind, clock, LogScrubber.ForCurrentUser, maxTotalBytes: 300 * 1024);
        File.Exists(yesterday).ShouldBeTrue("100 KB fit at start");

        var logger = provider.CreateLogger("Busy");
        for (var i = 0; i < 300; i++)
        {
            logger.LogInformation("line {Number} {Padding}", i, new string('x', 1000));
        }

        File.Exists(yesterday).ShouldBeFalse("after 256 KB more of today the older file went to keep the total");
    }

    [Fact]
    public void ACrashRecordIsWrittenEvenPastTheReserve()
    {
        var clock = Clock(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
        using var provider = new FileLoggerProvider(_folder, LogRules.AppKind, clock, LogScrubber.ForCurrentUser, maxBytes: 4000, reserveBytes: 800);
        var logger = provider.CreateLogger("Big");
        for (var i = 0; i < 100; i++)
        {
            logger.LogWarning("warning {Number} {Padding}", i, new string('w', 60));
        }

        for (var i = 0; i < 20; i++)
        {
            logger.LogCritical("crash {Number} {Padding}", i, new string('c', 60));
        }

        var text = ReadShared(Path.Combine(_folder, "app-2026-12-01.log"));
        text.ShouldNotContain("warning 99 ");
        text.ShouldContain("crash 19 ");
    }

    [Fact]
    public void AStartSweepsTheFolderForBothProcessesWithoutAPathInTheLockName()
    {
        LogRetentionBase.LockName(_folder).ShouldStartWith("TMConcept-logsweep-");
        LogRetentionBase.LockName(_folder).ShouldNotContain("loglimit");
        LogRetentionBase.LockName(_folder).ShouldBe(LogRetentionBase.LockName(_folder + Path.DirectorySeparatorChar));
    }

    [Fact]
    public void TheTwentyFirstUnreadableAnswerDeletesTheOldestAndOldOnesGoAfterSevenDays()
    {
        var clock = Clock(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        var log = new FileFailedAnswerLog(new LogFolder(_folder), new LogScrubber(@"C:\Users\S"), clock, NullLogger<FileFailedAnswerLog>.Instance);
        var folder = Path.Combine(_folder, FailedAnswerRules.Folder);
        for (var i = 1; i <= FailedAnswerRules.MaxCount; i++)
        {
            log.Keep("Topic suggestions", "answer number " + i);
            clock.Advance(TimeSpan.FromSeconds(1));
        }

        log.Files().Count.ShouldBe(20);
        var oldest = log.Files()[0];
        File.ReadAllText(oldest).ShouldContain("answer number 1");

        log.Keep("Topic suggestions", "answer number 21");

        log.Files().Count.ShouldBe(20);
        File.Exists(oldest).ShouldBeFalse("the oldest is deleted for good");
        File.ReadAllText(log.Files()[^1]).ShouldContain("answer number 21");
        Directory.EnumerateFiles(folder).Count().ShouldBe(20);

        clock.Advance(TimeSpan.FromDays(8));
        log.Keep("Scene plan", "a late one");
        Directory.EnumerateFiles(folder).ShouldHaveSingleItem("answers older than 7 days are deleted");
    }

    [Fact]
    public void AnUnreadableAnswerIsKeptMaskedAndCut()
    {
        var clock = Clock(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
        var log = new FileFailedAnswerLog(new LogFolder(_folder), new LogScrubber(@"C:\Users\S"), clock, NullLogger<FileFailedAnswerLog>.Instance);

        log.Keep("Scene plan", @"see C:\Users\S\x.txt key nvapi-abcdefghijklmnopABCDEFGH1234 " + new string('a', 100_000));

        var text = File.ReadAllText(log.Files().ShouldHaveSingleItem());
        text.ShouldContain("Work: Scene plan");
        text.ShouldContain(@"~\x.txt");
        text.ShouldNotContain("abcdefghijklmnopABCDEFGH1234");
        text.ShouldContain("bytes in all)");
        System.Text.Encoding.UTF8.GetByteCount(text).ShouldBeLessThan(FailedAnswerRules.MaxBytes + 500);
    }

    [Fact]
    public void EveryAssemblyOfTheAppCarriesItsSymbols()
    {
        foreach (var assembly in new[] { typeof(LogRules).Assembly, typeof(FailedAnswerRules).Assembly, typeof(TMConcept.Providers.Common.ProviderHttp).Assembly })
        {
            using var stream = File.OpenRead(assembly.Location);
            using var reader = new PEReader(stream);
            reader.ReadDebugDirectory().ShouldContain(e => e.Type == DebugDirectoryEntryType.EmbeddedPortablePdb, assembly.GetName().Name);
        }
    }

    [Fact]
    public void AStackTraceOfTheAppNamesFileAndLine()
    {
        // A failure inside the app's own code (not the test's): its trace line carries the source file and the line.
        var error = Should.Throw<ArgumentOutOfRangeException>(() => TMConcept.Core.Security.Redactor.Cut("x", -1));
        var trace = new System.Diagnostics.StackTrace(error, fNeedFileInfo: true);
        trace.GetFrames().ShouldContain(f => f.GetFileName() != null && f.GetFileName()!.EndsWith("Redactor.cs", StringComparison.Ordinal)
            && f.GetFileLineNumber() > 0);
        error.StackTrace!.ShouldContain("Redactor.cs:line ");
    }

    private static FakeTimeProvider Clock(DateTimeOffset start)
    {
        var clock = new FakeTimeProvider(start);
        clock.SetLocalTimeZone(TimeZoneInfo.Utc);
        return clock;
    }

    private static string ReadShared(string file)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private string Write(string name, long bytes)
    {
        var file = Path.Combine(_folder, name);
        using var stream = File.Create(file);
        stream.SetLength(bytes);
        return file;
    }

    private long Total() => Directory.EnumerateFiles(_folder, "*" + LogRules.Extension).Sum(f => new FileInfo(f).Length);

    /// <summary>App paths of which only the log folder is read.</summary>
    private sealed class LogFolder(string folder) : IAppPaths
    {
        public string LogDirectory => folder;

        public string DataDirectory => throw new NotSupportedException();

        public string DatabaseFile => throw new NotSupportedException();

        public string KeyFile => throw new NotSupportedException();

        public string BackupDirectory => throw new NotSupportedException();

        public string ToolsDirectory => throw new NotSupportedException();

        public string WorkDirectory => throw new NotSupportedException();

        public string LibraryDirectory => throw new NotSupportedException();
    }
}
