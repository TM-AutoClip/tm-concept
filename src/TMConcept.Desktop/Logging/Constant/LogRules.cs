namespace TMConcept.Desktop.Logging;

/// <summary>
/// Rules of the log files: one file per day and process kind (<c>logs/app-2026-11-06.log</c>, <c>logs/speech-worker-2026-11-06.log</c>),
/// kept for <see cref="KeepDays"/> days and at most <see cref="MaxTotalBytes"/> all together; one file of one day holds at most
/// <see cref="MaxDayBytes"/> (its warning reserve included).
/// </summary>
public static class LogRules
{
    /// <summary>Days a log file is kept (by the date in its name): a file from 7 days ago stays, one from 8 days ago is deleted.</summary>
    public const int KeepDays = 7;

    /// <summary>
    /// The most every log file of the folder (the app's and the speech worker's, every day kept) may take together (0.1.77, plan
    /// "gece-plani-1-aralik-concept": "Yerel günlük 7 gün, toplam ≤12 MB"). Past it the oldest file goes for good (<see cref="LogRetention"/>);
    /// today's files are never deleted for it, the per-day limit keeps them below it.
    /// </summary>
    public const long MaxTotalBytes = 12L * 1024 * 1024;

    /// <summary>
    /// The most one process kind's file of one day may take, its warning reserve included: a quarter of <see cref="MaxTotalBytes"/>, so the
    /// two files of today together leave half of the total to the older days. Only Critical entries (crash records) go past it.
    /// </summary>
    public const long MaxDayBytes = MaxTotalBytes / 4;

    /// <summary>
    /// The room at the end of <see cref="MaxDayBytes"/> kept for warnings and worse (1 Dec 2026, plan "gelistirici-todo-concept-plani" G1: a
    /// day whose file had reached the limit wrote nothing more, not even the crash record, so the crash of a chatty day could not be read). The
    /// last eighth of it is kept for Critical entries alone (<see cref="CrashLog"/>), so a flood of warnings cannot hide the crash either;
    /// a Critical entry is written even past it.
    /// </summary>
    public const long WarningReserveBytes = MaxDayBytes / 8;

    /// <summary>
    /// Largest size of one day's file for Information entries (the day's limit less the reserve); after it one warning line is written and
    /// only warnings, errors and crash records go on (in <see cref="WarningReserveBytes"/>) until the next day.
    /// </summary>
    public const long MaxFileBytes = MaxDayBytes - WarningReserveBytes;

    /// <summary>
    /// After this many bytes written by one process the folder's total is checked again (besides at start and at every new day), so a busy
    /// day cannot hold more than <see cref="MaxTotalBytes"/> for long.
    /// </summary>
    public const long SweepEveryBytes = 256L * 1024;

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
