using Microsoft.Extensions.Logging;

namespace TMConcept.Desktop.Instance;

/// <summary>What <see cref="SingleInstance"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface ISingleInstance : IDisposable
{
    /// <summary>Raised (on a pool thread) when a second start asks for the window.</summary>
    event EventHandler? ShowRequested;

    /// <summary>Where the pipe's problems are written (set once logging exists; the lock is taken before it).</summary>
    ILogger Logger { get; set; }

    /// <summary>Whether this is the first instance (it holds the lock file).</summary>
    bool IsFirst { get; }

    /// <summary>
    /// Asks the first instance to show its window; false when nobody answered (it is closing and stopped listening, or not listening yet).
    /// </summary>
    bool SignalFirst();

    /// <summary>
    /// The app is closing: a second start is no longer asked to wait for this window but waits for the lock (it is held until
    /// <see cref="Dispose"/>, after the exit work).
    /// </summary>
    void StopListening();
}
