namespace TMConcept.Desktop.Logging;

/// <summary>What <see cref="CrashLog"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface ICrashLog
{
    /// <summary>Hooks the process-wide events; <paramref name="terminating"/> runs after the entry is written when the process is ending.</summary>
    void Attach(Action? terminating = null);

    /// <summary>An unhandled exception of the process.</summary>
    void Unhandled(object? exceptionObject, bool terminating);

    /// <summary>A task exception nobody observed.</summary>
    void Unobserved(Exception exception);

    /// <summary>An exception that reached the interface thread (the app shows it and goes on).</summary>
    void Interface(Exception exception);
}
