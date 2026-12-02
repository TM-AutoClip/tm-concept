using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace TMConcept.Desktop.Logging;

/// <summary>
/// Daily log files in the data folder's <c>logs</c> folder, one per process kind (<see cref="DailyLogFile"/>): Information and above (no
/// Debug), kept 7 days and at most <see cref="LogRules.MaxTotalBytes"/> all together. Every entry goes through <see cref="LogScrubber"/> before it is written: secrets never reach the file even when a
/// provider or a tool echoes them, the user's home folder is written as <c>~</c> and e-mail addresses are masked.
/// </summary>
public sealed class FileLoggerProvider : ILoggerProvider, IFileLoggerProvider
{
    /// <summary>The lowest level written.</summary>
    public const LogLevel MinimumLevel = LogLevel.Information;

    private readonly ConcurrentDictionary<string, FileLogger> _loggers = new(StringComparer.Ordinal);
    private readonly IDailyLogFile _file;
    private readonly ILogScrubber _scrubber;
    private readonly TimeProvider _clock;

    /// <summary>Writes the file of <paramref name="kind"/> (<see cref="LogRules.Kinds"/>) in <paramref name="directory"/>.</summary>
    public FileLoggerProvider(string directory, string kind, TimeProvider clock, ILogScrubber scrubber, long maxBytes = LogRules.MaxFileBytes,
        long reserveBytes = LogRules.WarningReserveBytes, long maxTotalBytes = LogRules.MaxTotalBytes)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(scrubber);
        _clock = clock;
        _scrubber = scrubber;
        _file = new DailyLogFile(directory, kind, clock, _scrubber, maxBytes, reserveBytes, maxTotalBytes);
    }

    /// <summary>The file written now.</summary>
    public string CurrentFile => _file.CurrentFile;

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => _loggers.GetOrAdd(categoryName, name => new FileLogger(name, this));

    /// <inheritdoc />
    public void Dispose()
    {
        _loggers.Clear();
        _file.Dispose();
    }

    /// <summary>Formats, scrubs and appends one entry.</summary>
    internal void Write(LogLevel level, string category, EventId eventId, string message, Exception? exception) =>
        _file.Write(_scrubber.Scrub(LogLine.Format(_clock.GetLocalNow(), level, category, eventId, message, exception)), level);
}
