namespace TMConcept.Desktop.Memory;

/// <summary>
/// Gives memory back to the system after a large piece of work ends (a video job, closing the player). 0.1.88 review: was the static class
/// <c>MemoryRelease</c>, listed as a pure helper although it changes a process-wide collector setting and blocks the process; a service from
/// the container now.
/// </summary>
public interface IMemoryRelease
{
    /// <summary>Collects now and logs the managed heap before and after; <paramref name="reason"/> names the work that ended.</summary>
    void Now(string reason);
}
