using Microsoft.Extensions.Logging;

namespace TMConcept.Desktop.Logging;

/// <summary>What <see cref="FileLoggerProvider"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IFileLoggerProvider : ILoggerProvider
{
    /// <summary>The file written now.</summary>
    string CurrentFile { get; }

    /// <summary>Formats, scrubs and appends one entry.</summary>
    void Write(LogLevel level, string category, EventId eventId, string message, Exception? exception);
}
