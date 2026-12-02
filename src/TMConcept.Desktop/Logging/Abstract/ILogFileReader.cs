namespace TMConcept.Desktop.Logging;

/// <summary>What <see cref="LogFileReader"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface ILogFileReader
{
    /// <summary>The days with a log file, newest first.</summary>
    IReadOnlyList<DateOnly> Days();

    /// <summary>The files of <paramref name="day"/> with the process kind that writes each.</summary>
    IReadOnlyList<(string File, string Source)> Files(DateOnly day);

    /// <summary>Every entry of <paramref name="day"/> (both processes), oldest first; with the length read of each file (for the tail).</summary>
    (IReadOnlyList<LogEntry> Entries, IReadOnlyDictionary<string, long> Read) ReadDay(DateOnly day);
}
