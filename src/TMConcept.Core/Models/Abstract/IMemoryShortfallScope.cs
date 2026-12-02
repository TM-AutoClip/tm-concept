namespace TMConcept.Core.Models;

/// <summary>
/// Whether the current flow runs unattended (the video queue in night mode): then a memory shortfall is not asked about
/// (<see cref="IMemoryWaiter"/>), it fails the video (<see cref="MemoryShortfallScope"/>; code layout 3, 0.1.86: a service of the app's
/// container instead of a static class, one instance shared by the queue that opens the scope and the waiter that reads it).
/// </summary>
public interface IMemoryShortfallScope
{
    /// <summary>Whether nobody should be asked now.</summary>
    bool IsUnattended { get; }

    /// <summary>
    /// Opens a scope for the calling flow (call it outside an async method's own body, or await the work inside the using): every await that
    /// follows in this flow sees <paramref name="unattended"/>; disposing it restores the scope before.
    /// </summary>
    IUnattendedScope Begin(Func<bool> unattended);
}
