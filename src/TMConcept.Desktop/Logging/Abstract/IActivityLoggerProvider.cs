using Microsoft.Extensions.Logging;

namespace TMConcept.Desktop.Logging;

/// <summary>What <see cref="ActivityLoggerProvider"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IActivityLoggerProvider : ILoggerProvider
{

    /// <summary>The panel's text of one entry: one line, masked, short.</summary>
    string Text(string category, string message, Exception? exception);

    /// <summary>Shows one entry in the panel (never throws: a log line must not break the code that wrote it).</summary>
    void Forward(LogLevel level, string category, string message, Exception? exception);
}
