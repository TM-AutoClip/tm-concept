using Microsoft.Extensions.Logging;

namespace TMConcept.Desktop.Logging;

/// <summary>What <see cref="DailyLogFile"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IDailyLogFile : IDisposable
{
    /// <summary>The log folder.</summary>
    string Folder { get; }

    /// <summary>The file written now.</summary>
    string CurrentFile { get; }

    /// <summary>Appends one Information entry (thread-safe; a new day opens a new file first).</summary>
    void Write(string entry);

    /// <summary>
    /// Appends one entry of <paramref name="level"/> (thread-safe; a new day opens a new file first). A warning or worse is written through to
    /// the disk at once, any other entry within <see cref="LogRules.DiskFlushEvery"/>.
    /// </summary>
    void Write(string entry, LogLevel level);
}
