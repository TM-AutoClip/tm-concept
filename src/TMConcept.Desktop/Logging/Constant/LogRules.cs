namespace TMConcept.Desktop.Logging;

/// <summary>
/// Rules of the log files: one file per day and process kind (<c>logs/app-2026-11-06.log</c>, <c>logs/speech-worker-2026-11-06.log</c>),
/// kept for <see cref="KeepDays"/> days, at most <see cref="MaxFileBytes"/> per file and day.
/// </summary>
public static class LogRules
{
    /// <summary>Days a log file is kept (by the date in its name): a file from 7 days ago stays, one from 8 days ago is deleted.</summary>
    public const int KeepDays = 7;

    /// <summary>
    /// Largest size of one day's file for Information entries; after it one warning line is written and only warnings, errors and crash
    /// records go on (in <see cref="WarningReserveBytes"/>) until the next day.
    /// </summary>
    public const long MaxFileBytes = 20L * 1024 * 1024;

    /// <summary>
    /// The room above <see cref="MaxFileBytes"/> kept for warnings and worse (1 Dec 2026, plan "gelistirici-todo-concept-plani" G1: a day
    /// whose file had reached the limit wrote nothing more, not even the crash record, so the crash of a chatty day could not be read). The
    /// last eighth of it is kept for Critical entries alone (<see cref="CrashLog"/>), so a flood of warnings cannot hide the crash either.
    /// </summary>
    public const long WarningReserveBytes = 2L * 1024 * 1024;

    /// <summary>
    /// Longest time an entry waits before it is written through to the disk (a warning or an error goes at once). Flushing every line
    /// through would cost a disk write each time; without it Explorer shows the open file as 0 bytes and a crash could lose the last lines.
    /// </summary>
    public static readonly TimeSpan DiskFlushEvery = TimeSpan.FromSeconds(3);

    /// <summary>The window process.</summary>
    public const string AppKind = "app";

    /// <summary>The speech worker process (<c>--speech-worker</c>).</summary>
    public const string SpeechWorkerKind = "speech-worker";

    /// <summary>File extension of a log file.</summary>
    public const string Extension = ".log";

    /// <summary>Every process kind that writes a log file.</summary>
    public static readonly IReadOnlyList<string> Kinds = [AppKind, SpeechWorkerKind];
}
