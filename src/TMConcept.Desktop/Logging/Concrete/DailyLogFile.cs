using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace TMConcept.Desktop.Logging;

/// <summary>
/// The log file of one process kind: <c>&lt;kind&gt;-yyyy-MM-dd.log</c> by the local date, a new file at midnight while the program runs. Each
/// start and each new file begins with <see cref="Header"/>. The file is opened for appending and shared (another process of the
/// same kind, or a problem report reading it, can use it at the same time); every entry is handed to the system at once and written
/// through to the disk (<c>Flush(true)</c>) right after a warning or worse, otherwise at most <see cref="LogRules.DiskFlushEvery"/> later
/// (so Explorer shows the real size of the open file and the lines survive a crash). Processes of the same kind take a named lock around
/// "go to the end and write", so a second start or a second worker never overwrites lines of the other. After the daily size limit one
/// warning line is written and only warnings, errors and crash records go on, in a reserve above the limit
/// (<see cref="LogRules.WarningReserveBytes"/>; its last eighth only for Critical entries), until the next day; a Critical entry is written
/// even past the reserve (0.1.77: a crash record is never lost). Old files and the oldest files past the folder's total
/// (<see cref="LogRules.MaxTotalBytes"/>) are swept for good (<see cref="ILogRetention"/>) at start, at every day change and after every
/// <see cref="LogRules.SweepEveryBytes"/> this process wrote; a file that cannot be deleted is written as a warning line. When a day's file cannot be opened at first, the
/// header and the sweep come with the first entry that opens it.
/// </summary>
public sealed class DailyLogFile : IDisposable, IDailyLogFile
{
    private const string Category = "TMConcept.Logging";
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);
    private readonly string _kind;
    private readonly TimeProvider _clock;
    private readonly long _maxBytes;
    private readonly long _reserveBytes;
    private readonly ILogScrubber _scrubber;
    private readonly ILogRetention _retention;
    private readonly Mutex? _shared;
    private readonly Lock _gate = new();
    private FileStream? _stream;
    private DateOnly _day = DateOnly.MinValue;
    private DateOnly _headerDay = DateOnly.MinValue;
    private readonly ITimer _flusher;
    // The lowest level still written today: Trace until the daily limit, Warning in the reserve, Critical in its last part, None after it.
    private LogLevel _floor = LogLevel.Trace;
    private bool _disposed;
    private bool _dirty;
    private long _flushedAt;
    // Bytes this process wrote since the folder's total was last checked.
    private long _sinceSweep;

    /// <summary>Opens today's file of <paramref name="kind"/> in <paramref name="directory"/> (created if missing) and writes the header.</summary>
    public DailyLogFile(string directory, string kind, TimeProvider clock, ILogScrubber scrubber, long maxBytes = LogRules.MaxFileBytes,
        long reserveBytes = LogRules.WarningReserveBytes, long maxTotalBytes = LogRules.MaxTotalBytes)
    {
        ArgumentException.ThrowIfNullOrEmpty(directory);
        ArgumentException.ThrowIfNullOrEmpty(kind);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(scrubber);
        Folder = directory;
        _kind = kind;
        _clock = clock;
        _maxBytes = maxBytes;
        _reserveBytes = Math.Max(0, reserveBytes);
        _scrubber = scrubber;
        // The log file is made before the services exist (it logs their start, and the speech worker has none): its retention is made here.
        _retention = new LogRetention(maxTotalBytes);
        Directory.CreateDirectory(directory);
        _shared = SharedLock(directory, kind);
        lock (_gate)
        {
            Open(Today());
            ToDisk();
        }

        _flusher = clock.CreateTimer(_ => FlushPending(), null, LogRules.DiskFlushEvery, LogRules.DiskFlushEvery);
    }

    /// <summary>How many times the file was written through to the disk (tests read it).</summary>
    internal int DiskFlushes { get; private set; }

    /// <summary>The log folder.</summary>
    public string Folder { get; }

    /// <summary>The file written now.</summary>
    public string CurrentFile => Path.Combine(Folder, LogFileName.For(_kind, _day));

    /// <summary>Appends one Information entry (thread-safe; a new day opens a new file first).</summary>
    public void Write(string entry) => Write(entry, LogLevel.Information);

    /// <summary>
    /// Appends one entry of <paramref name="level"/> (thread-safe; a new day opens a new file first). A warning or worse is written through to
    /// the disk at once, any other entry within <see cref="LogRules.DiskFlushEvery"/>.
    /// </summary>
    public void Write(string entry, LogLevel level)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            var today = Today();
            if (today != _day || _stream is null)
            {
                Open(today);
            }

            _sinceSweep += Append(entry, level, warnWhenFull: true);
            if (_sinceSweep >= LogRules.SweepEveryBytes)
            {
                _sinceSweep = 0;
                foreach (var failure in Sweep(today))
                {
                    Append(failure, LogLevel.Warning, warnWhenFull: false);
                }
            }

            _dirty = true;
            if (level >= LogLevel.Warning || _clock.GetElapsedTime(_flushedAt) >= LogRules.DiskFlushEvery)
            {
                ToDisk();
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _flusher.Dispose();
        lock (_gate)
        {
            if (!_disposed)
            {
                ToDisk();
            }

            _disposed = true;
            _stream?.Dispose();
            _stream = null;
            _shared?.Dispose();
        }
    }

    /// <summary>The name of the lock the processes writing this folder's files of <paramref name="kind"/> share (no path in it).</summary>
    internal static string LockName(string directory, string kind)
    {
        var full = Path.GetFullPath(directory).TrimEnd('\\', '/');
        var key = OperatingSystem.IsWindows() ? full.ToUpperInvariant() : full;
        return "TMConcept-log-" + kind + "-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..16];
    }

    /// <summary>The shared lock; <c>null</c> when the system refuses it (then each process still writes at the end of the file).</summary>
    private static Mutex? SharedLock(string directory, string kind)
    {
        try
        {
            return new Mutex(false, LockName(directory, kind));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or WaitHandleCannotBeOpenedException or PlatformNotSupportedException)
        {
            System.Diagnostics.Debug.WriteLine("The shared log lock could not be created: " + ex.Message);
            return null;
        }
    }

    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    /// <summary>The timer: writes through what is still waiting.</summary>
    private void FlushPending()
    {
        lock (_gate)
        {
            if (_dirty && !_disposed)
            {
                ToDisk();
            }
        }
    }

    /// <summary>Writes the system's buffer of the file through to the disk (inside the gate); a failure only loses this write-through.</summary>
    private void ToDisk()
    {
        _dirty = false;
        _flushedAt = _clock.GetTimestamp();
        if (_stream is null)
        {
            return;
        }

        try
        {
            _stream.Flush(flushToDisk: true);
            DiskFlushes++;
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine("Log file flush failed: " + ex.Message);
        }
    }

    private void Open(DateOnly today)
    {
        _stream?.Dispose();
        _stream = null;
        if (today != _day)
        {
            _floor = LogLevel.Trace;
        }

        _day = today;
        try
        {
            _stream = new FileStream(CurrentFile, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.None);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The log itself cannot be written (a read-only or full disk): the debugger output is the last place left; the next entry tries again.
            System.Diagnostics.Debug.WriteLine("Log file could not be opened: " + ex.Message);
            return;
        }

        if (_headerDay == today)
        {
            // Reopened after a write failure on the same day: no second header, no second sweep.
            return;
        }

        _headerDay = today;
        _sinceSweep = 0;
        Append(Header(), LogLevel.Information, warnWhenFull: false);
        foreach (var failure in Sweep(today))
        {
            Append(failure, LogLevel.Warning, warnWhenFull: false);
        }
    }

    /// <summary>
    /// The first line of a log file and of every start: <c>=== TM Concept 0.1.4+… · app · Windows … · X64 · .NET 10.0.x · process 1234 ===</c>
    /// (0.1.88 review: was <c>AppIdentity.Header</c>; the process id is this process's, not a fixed fact of the program).
    /// </summary>
    private string Header() =>
        "=== " + AppIdentity.Name + " " + AppIdentity.Version + " · " + _kind + " · " + AppIdentity.Os + " · " + AppIdentity.Architecture + " · "
        + AppIdentity.Runtime + " · process " + Environment.ProcessId + " ===";

    private List<string> Sweep(DateOnly today)
    {
        var failures = new List<string>();
        try
        {
            _retention.Sweep(Folder, today, (name, ex) => failures.Add(Entry(LogLevel.Warning,
                "An old log file could not be deleted (" + name + "): " + ex.GetType().Name + ": " + ex.Message)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            failures.Add(Entry(LogLevel.Warning, "The log folder could not be read to delete old files: " + ex.GetType().Name + ": " + ex.Message));
        }

        return failures;
    }

    private string Entry(LogLevel level, string message) => _scrubber.Scrub(LogLine.Format(_clock.GetLocalNow(), level, Category, default, message, null));

    /// <summary>The size an entry of <paramref name="level"/> may grow the file to (a Critical entry: any; the folder's sweep makes room).</summary>
    private long Limit(LogLevel level) => level switch
    {
        >= LogLevel.Critical => long.MaxValue,
        >= LogLevel.Warning => _maxBytes + _reserveBytes - (_reserveBytes / 8),
        _ => _maxBytes,
    };

    /// <summary>The lowest level written after an entry of <paramref name="level"/> found no room (a Critical entry always finds room).</summary>
    private static LogLevel FloorAfter(LogLevel level) => level switch
    {
        >= LogLevel.Warning => LogLevel.Critical,
        _ => LogLevel.Warning,
    };

    /// <summary>The one line written when the floor rises.</summary>
    private string? Notice(LogLevel floor)
    {
        var megabytes = (_maxBytes / (1024.0 * 1024)).ToString("0.#", CultureInfo.InvariantCulture);
        return floor switch
        {
            LogLevel.Warning => Entry(LogLevel.Warning, "This log file reached its daily size limit (" + megabytes
                + " MB); until tomorrow only warnings, errors and crash records are written to it"),
            LogLevel.Critical => Entry(LogLevel.Warning, "This log file's room for warnings is full too; until tomorrow only crash records are written to it"),
            _ => null,
        };
    }

    /// <summary>Appends one entry if there is room for its level; returns the bytes written (0: none).</summary>
    private long Append(string entry, LogLevel level, bool warnWhenFull)
    {
        if (_stream is null || level < _floor)
        {
            return 0;
        }

        var locked = TakeShared();
        try
        {
            // Another process of the same kind may have written meanwhile: always at the end, under the shared lock.
            var length = _stream.Seek(0, SeekOrigin.End);
            var bytes = Utf8.GetBytes(entry + Environment.NewLine);
            if (length + bytes.Length > Limit(level))
            {
                // The floor only rises (a warning finding no room while Information was still written moves it straight to Critical).
                var floor = FloorAfter(level);
                if (floor <= _floor)
                {
                    return 0;
                }

                _floor = floor;
                if (warnWhenFull && Notice(floor) is { } notice)
                {
                    var line = Utf8.GetBytes(notice + Environment.NewLine);
                    _stream.Write(line);
                    _stream.Flush();
                    return line.Length;
                }

                return 0;
            }

            _stream.Write(bytes);
            _stream.Flush();
            return bytes.Length;
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or UnauthorizedAccessException or NotSupportedException)
        {
            System.Diagnostics.Debug.WriteLine("Log file write failed: " + ex.Message);
            _stream?.Dispose();
            _stream = null;
            return 0;
        }
        finally
        {
            if (locked)
            {
                _shared!.ReleaseMutex();
            }
        }
    }

    /// <summary>Takes the shared lock; a process that died holding it leaves it to the next one. Waits at most 2 s, then writes anyway.</summary>
    private bool TakeShared()
    {
        try
        {
            return _shared?.WaitOne(TimeSpan.FromSeconds(2)) ?? false;
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }
}
