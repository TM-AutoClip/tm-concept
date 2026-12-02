namespace TMConcept.Core.Models;

/// <summary>
/// Whether the current flow runs unattended (the video queue in night mode): then a memory shortfall is not asked about
/// (<see cref="IMemoryWaiter"/>), it fails the video. The queue opens a scope around each video with a function that reads the night mode
/// checkbox, so ticking or clearing it while the queue runs counts at the next decision. Flows outside a scope are attended. One instance for
/// the app (a singleton of the container): the flow's value lives in its own async-local slot.
/// </summary>
public sealed class MemoryShortfallScope : IMemoryShortfallScope
{
    private readonly AsyncLocal<Func<bool>?> _current = new();

    /// <inheritdoc />
    public bool IsUnattended => _current.Value?.Invoke() == true;

    /// <inheritdoc />
    public IUnattendedScope Begin(Func<bool> unattended)
    {
        ArgumentNullException.ThrowIfNull(unattended);
        var before = _current.Value;
        _current.Value = unattended;
        return new UnattendedScope(_current, before);
    }
}
